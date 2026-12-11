import { useCallback, useEffect, useRef, useState } from 'react';
import { Alert, ScrollView, StyleSheet, Text, View } from 'react-native';
import { RealMap } from '../components/journey/RealMap';
import { RouteMap } from '../components/journey/RouteMap';
import { SafetyCheckModal } from '../components/journey/SafetyCheckModal';
import { SosButton } from '../components/journey/SosButton';
import { StatusBadge } from '../components/journey/StatusBadge';
import { TimelineList } from '../components/journey/TimelineList';
import { Button } from '../components/ui/Button';
import { Card } from '../components/ui/Card';
import { EmptyView } from '../components/ui/EmptyView';
import { ErrorView } from '../components/ui/ErrorView';
import { LoadingView } from '../components/ui/LoadingView';
import { ScreenContainer } from '../components/ui/ScreenContainer';
import { useJourney } from '../context/JourneyContext';
import { ROUTES } from '../navigation/routes';
import { getJourney, getTimeline, sendEvent } from '../services/journeyApi';
import { distanceMeters, watchPosition } from '../services/geo';
import { colors } from '../theme/colors';
import { radius, spacing } from '../theme/spacing';
import { typography } from '../theme/typography';

const POLL_INTERVAL_MS = 5000;
const SAFETY_CHECK_INTERVAL_MS = 60000;
const GPS_SEND_INTERVAL_MS = 20000;
const GPS_SEND_METRES = 25;
const SHOW_DEV_TOOLS = true;

// Moves currentIndex to the furthest place seen in the timeline.
function deriveIndex(route, events) {
  if (!Array.isArray(route) || route.length === 0) return 0;
  let index = 0;

  for (const event of events || []) {
    if (event.eventType === 'LOCATION_UPDATE' && event.place) {
      const found = route.indexOf(event.place);
      if (found > index) index = found;
    }
    if (event.eventType === 'ARRIVED') index = route.length - 1;
  }

  return index;
}

export default function ActiveJourneyScreen({ route, navigation }) {
  const journeyId = route?.params?.journeyId;
  const { clearJourney } = useJourney();

  const [journey, setJourney] = useState(null);
  const [timeline, setTimeline] = useState([]);
  const [currentIndex, setCurrentIndex] = useState(0);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [actionError, setActionError] = useState('');
  const [sending, setSending] = useState(false);
  const [connectionLost, setConnectionLost] = useState(false);
  const [safetyVisible, setSafetyVisible] = useState(false);
  const [livePoint, setLivePoint] = useState(null);
  const [gpsError, setGpsError] = useState('');

  const scrollRef = useRef(null);
  const indexRef = useRef(0);
  const statusRef = useRef('ACTIVE');
  const safetyRef = useRef(false);
  const sendingRef = useRef(false);
  const lastTimelineCount = useRef(0);
  const lastGpsSend = useRef({ at: 0, lat: null, lng: null });

  useEffect(() => {
    indexRef.current = currentIndex;
  }, [currentIndex]);

  useEffect(() => {
    statusRef.current = journey?.status || 'ACTIVE';
  }, [journey]);

  useEffect(() => {
    safetyRef.current = safetyVisible;
  }, [safetyVisible]);

  // First load: journey + timeline.
  const loadInitial = useCallback(async () => {
    if (!journeyId) {
      setLoadError('Missing journey id.');
      setLoading(false);
      return;
    }

    setLoading(true);
    setLoadError('');
    setConnectionLost(false);

    try {
      const [journeyData, timelineData] = await Promise.all([
        getJourney(journeyId),
        getTimeline(journeyId),
      ]);
      const events = Array.isArray(timelineData) ? timelineData : [];
      setJourney(journeyData);
      setTimeline(events);
      setCurrentIndex(deriveIndex(journeyData?.route, events));
    } catch (err) {
      setLoadError(err?.message || 'Could not load the journey.');
    } finally {
      setLoading(false);
    }
  }, [journeyId]);

  useEffect(() => {
    loadInitial();
  }, [loadInitial]);

  // Poll the journey status and timeline every 5 seconds.
  const refresh = useCallback(async () => {
    if (!journeyId) return;

    try {
      const [journeyData, timelineData] = await Promise.all([
        getJourney(journeyId),
        getTimeline(journeyId),
      ]);
      setJourney(journeyData);
      setTimeline(Array.isArray(timelineData) ? timelineData : []);
      setConnectionLost(false);

      if (journeyData?.status === 'COMPLETED' && Array.isArray(journeyData.route)) {
        setCurrentIndex(journeyData.route.length - 1);
      }
    } catch {
      // Keep the last known data and show the banner instead of crashing.
      setConnectionLost(true);
    }
  }, [journeyId]);

  useEffect(() => {
    const id = setInterval(() => {
      const status = statusRef.current;
      if (status === 'COMPLETED' || status === 'SOS') return;
      refresh();
    }, POLL_INTERVAL_MS);

    return () => clearInterval(id);
  }, [refresh]);

  // Opens the safety prompt and records that the app asked.
  const openSafetyCheck = useCallback(async () => {
    if (!journeyId) return;
    if (statusRef.current === 'COMPLETED' || statusRef.current === 'SOS') return;
    if (safetyRef.current) return;

    setSafetyVisible(true);
    try {
      await sendEvent(journeyId, 'SAFETY_CHECK');
    } catch {
      // Even if the event fails, keep the prompt so the user can answer.
    }
  }, [journeyId]);

  // Safety prompt every 60 seconds while the journey is active.
  useEffect(() => {
    const id = setInterval(() => {
      const status = statusRef.current;
      if (status === 'COMPLETED' || status === 'SOS') return;
      if (safetyRef.current) return;
      openSafetyCheck();
    }, SAFETY_CHECK_INTERVAL_MS);

    return () => clearInterval(id);
  }, [openSafetyCheck]);

  // Live GPS: watch the device position and stream it to the backend as
  // LOCATION_UPDATE events (at most every 25 m or every 20 s).
  useEffect(() => {
    if (!journeyId) return undefined;

    let active = true;
    let subscription = null;

    (async () => {
      try {
        subscription = await watchPosition(
          (point) => {
            if (!active) return;

            setLivePoint(point);
            setGpsError('');

            const previous = lastGpsSend.current;
            const moved =
              previous.lat === null ? Number.POSITIVE_INFINITY : distanceMeters(previous, point);
            const elapsed = Date.now() - previous.at;

            if (moved >= GPS_SEND_METRES || elapsed >= GPS_SEND_INTERVAL_MS) {
              lastGpsSend.current = { at: Date.now(), lat: point.lat, lng: point.lng };
              sendEvent(journeyId, 'LOCATION_UPDATE', currentPlace(), null, point).catch(() => {
                // A dropped GPS event must never block the journey screen.
              });
            }
          },
          (error) => {
            if (active) setGpsError(error?.message || 'Could not read the GPS.');
          }
        );
      } catch (error) {
        if (active) setGpsError(error?.message || 'Could not start GPS tracking.');
      }
    })();

    return () => {
      active = false;
      subscription?.remove?.();
    };
    // currentPlace reads from a ref, so journeyId is the only real dependency.
  }, [journeyId]);

  // Auto scroll the timeline to the newest event.
  useEffect(() => {
    if (timeline.length > lastTimelineCount.current) {
      scrollRef.current?.scrollToEnd({ animated: true });
    }
    lastTimelineCount.current = timeline.length;
  }, [timeline]);

  // Close the safety prompt when the journey ends.
  useEffect(() => {
    if ((journey?.status === 'COMPLETED' || journey?.status === 'SOS') && safetyVisible) {
      setSafetyVisible(false);
    }
  }, [journey?.status, safetyVisible]);

  const currentPlace = () => journey?.route?.[indexRef.current] ?? null;

  // Sends an event, then refreshes so the badge/timeline update right away.
  const runAction = async (action) => {
    if (sendingRef.current) return;
    sendingRef.current = true;
    setSending(true);
    setActionError('');

    try {
      await action();
      await refresh();
    } catch (err) {
      setActionError(err?.message || 'Could not send the update.');
    } finally {
      sendingRef.current = false;
      setSending(false);
    }
  };

  const handleImSafe = () => {
    runAction(() => sendEvent(journeyId, 'IM_SAFE', currentPlace()));
  };

  const handleSos = () => {
    Alert.alert('Send SOS?', 'This will alert your trusted contacts.', [
      { text: 'Cancel', style: 'cancel' },
      {
        text: 'Send SOS',
        style: 'destructive',
        onPress: () => runAction(() => sendEvent(journeyId, 'SOS', currentPlace())),
      },
    ]);
  };

  const handleNextPlace = () => {
    const routePlaces = journey?.route || [];
    const nextIndex = Math.min(indexRef.current + 1, routePlaces.length - 1);
    if (nextIndex === indexRef.current) return;

    runAction(async () => {
      const place = routePlaces[nextIndex];
      await sendEvent(journeyId, 'LOCATION_UPDATE', place);
      setCurrentIndex(nextIndex);

      if (nextIndex === routePlaces.length - 1) {
        await sendEvent(journeyId, 'ARRIVED', place);
      }
    });
  };

  const handleSafetySafe = () => {
    setSafetyVisible(false);
    runAction(() => sendEvent(journeyId, 'IM_SAFE', currentPlace()));
  };

  const handleSafetyHelp = () => {
    setSafetyVisible(false);
    runAction(() => sendEvent(journeyId, 'SOS', currentPlace()));
  };

  const handleDone = () => {
    clearJourney();
    navigation.navigate(ROUTES.Main);
  };

  if (loading) {
    return (
      <ScreenContainer>
        <LoadingView message="Loading journey..." />
      </ScreenContainer>
    );
  }

  if (loadError) {
    return (
      <ScreenContainer>
        <ErrorView message={loadError} onRetry={loadInitial} />
      </ScreenContainer>
    );
  }

  if (!journey) {
    return (
      <ScreenContainer>
        <EmptyView title="Journey not found" message="This journey could not be loaded." />
      </ScreenContainer>
    );
  }

  const status = journey.status || 'ACTIVE';
  const routePlaces = journey.route || [];
  const geometry = Array.isArray(journey.geometry) ? journey.geometry : [];
  const hasRealRoute = geometry.length > 1;
  const isCompleted = status === 'COMPLETED';
  const isSos = status === 'SOS';

  const destinationPoint = journey.destinationPoint;
  const remainingMetres =
    livePoint && destinationPoint ? Math.round(distanceMeters(livePoint, destinationPoint)) : null;

  const gpsLine = gpsError
    ? gpsError
    : livePoint
      ? `Live GPS ${livePoint.lat.toFixed(5)}, ${livePoint.lng.toFixed(5)}${
          remainingMetres !== null ? ` · ${(remainingMetres / 1000).toFixed(2)} km to destination` : ''
        }`
      : 'Waiting for GPS...';

  return (
    <ScreenContainer>
      <ScrollView ref={scrollRef} contentContainerStyle={styles.content}>
        <Card style={styles.headerCard}>
          <View style={styles.headerTop}>
            <Text style={styles.eta}>{journey.etaMinutes} min</Text>
            <StatusBadge status={status} />
          </View>
          {hasRealRoute ? (
            <RealMap route={geometry} live={livePoint} height={220} />
          ) : (
            <RouteMap route={routePlaces} currentIndex={currentIndex} />
          )}
          <Text style={styles.routeText}>
            {journey.start} to {journey.destination}
          </Text>
          <Text style={[styles.gpsText, gpsError ? styles.gpsError : null]}>{gpsLine}</Text>
        </Card>

        {connectionLost ? (
          <View style={styles.banner}>
            <Text style={styles.bannerText}>Connection lost, retrying...</Text>
          </View>
        ) : null}

        {actionError ? <Text style={styles.error}>{actionError}</Text> : null}

        {isSos ? (
          <Card style={[styles.stateCard, styles.sosCard]}>
            <Text style={styles.sosTitle}>SOS sent</Text>
            <Text style={styles.stateText}>Your trusted contacts have been alerted.</Text>
            <Button title="Done" onPress={handleDone} style={styles.stateButton} />
          </Card>
        ) : isCompleted ? (
          <Card style={styles.stateCard}>
            <Text style={styles.completedTitle}>You've arrived</Text>
            <Text style={styles.stateText}>
              {journey.start} to {journey.destination} · {journey.etaMinutes} min
            </Text>
            <Button title="Done" onPress={handleDone} style={styles.stateButton} />
          </Card>
        ) : (
          <View style={styles.actions}>
            <Button
              title={hasRealRoute ? "I've arrived" : 'Next place'}
              onPress={handleNextPlace}
              disabled={sending}
            />
            <Button
              title="I'm safe"
              variant="secondary"
              onPress={handleImSafe}
              disabled={sending}
            />
            {SHOW_DEV_TOOLS ? (
              <Button
                title="Test safety check"
                variant="outline"
                onPress={openSafetyCheck}
                disabled={sending || safetyVisible}
              />
            ) : null}
            <SosButton onPress={handleSos} disabled={sending} />
          </View>
        )}

        <Text style={styles.sectionTitle}>Timeline</Text>
        <TimelineList events={timeline} />
      </ScrollView>

      <SafetyCheckModal
        visible={safetyVisible}
        onSafe={handleSafetySafe}
        onHelp={handleSafetyHelp}
      />
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  content: {
    paddingBottom: spacing.lg,
  },
  headerCard: {
    marginBottom: spacing.lg,
    gap: spacing.sm,
  },
  headerTop: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: spacing.sm,
  },
  eta: {
    color: colors.primary,
    fontSize: typography.sizes.display,
    fontWeight: typography.weights.semibold,
    lineHeight: typography.lineHeights.display,
    fontFamily: typography.family,
  },
  routeText: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  gpsText: {
    color: colors.textMuted,
    fontSize: typography.sizes.xs,
    fontFamily: typography.family,
  },
  gpsError: {
    color: colors.warning,
  },
  banner: {
    borderRadius: radius.field,
    backgroundColor: colors.surface,
    borderWidth: 1,
    borderColor: colors.warning,
    padding: spacing.sm,
    marginBottom: spacing.md,
  },
  bannerText: {
    color: colors.warning,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
    textAlign: 'center',
  },
  error: {
    color: colors.danger,
    fontSize: typography.sizes.sm,
    marginBottom: spacing.md,
    fontFamily: typography.family,
  },
  actions: {
    gap: spacing.md,
    marginBottom: spacing.xl,
  },
  stateCard: {
    marginBottom: spacing.xl,
    gap: spacing.sm,
  },
  sosCard: {
    borderWidth: 1,
    borderColor: colors.danger,
    backgroundColor: colors.surface,
  },
  sosTitle: {
    color: colors.danger,
    fontSize: typography.sizes.xl,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
  },
  completedTitle: {
    color: colors.text,
    fontSize: typography.sizes.xl,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
  },
  stateText: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  stateButton: {
    marginTop: spacing.sm,
  },
  sectionTitle: {
    color: colors.text,
    fontSize: typography.sizes.md,
    fontWeight: typography.weights.semibold,
    marginBottom: spacing.md,
    fontFamily: typography.family,
  },
});
