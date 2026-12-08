import { useCallback, useEffect, useState } from 'react';
import { RefreshControl, ScrollView, StyleSheet, Text, View } from 'react-native';
import { Card } from '../components/ui/Card';
import { EmptyView } from '../components/ui/EmptyView';
import { ErrorView } from '../components/ui/ErrorView';
import { LoadingView } from '../components/ui/LoadingView';
import { ScreenContainer } from '../components/ui/ScreenContainer';
import { StatusBadge } from '../components/history/StatusBadge';
import { getJourneyById, getJourneyTimeline } from '../services/historyApi';
import { colors } from '../theme/colors';
import { radius, spacing } from '../theme/spacing';
import { typography } from '../theme/typography';

function formatDateTime(value) {
  if (!value) return 'Unknown time';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return String(value);
  return date.toLocaleString();
}

function formatTime(value) {
  if (!value) return '--:--';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return String(value);
  return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', hour12: false });
}

function formatRoute(route, start, destination) {
  if (Array.isArray(route) && route.length > 0) return route.join(' > ');
  return `${start || '?'} > ${destination || '?'}`;
}

function eventTone(eventType) {
  if (eventType === 'SOS') return colors.danger;
  if (eventType === 'DEVIATION' || eventType === 'SAFETY_CHECK') return colors.warning;
  return colors.primary;
}

export default function JourneyDetailScreen({ route }) {
  const journeyId = route?.params?.journeyId;
  const [journey, setJourney] = useState(null);
  const [timeline, setTimeline] = useState([]);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState('');

  const loadDetails = useCallback(
    async ({ showSpinner = true } = {}) => {
      if (!journeyId) {
        setError('Missing journey id.');
        setLoading(false);
        return;
      }
      if (showSpinner) setLoading(true);
      setError('');
      try {
        const [journeyData, timelineData] = await Promise.all([
          getJourneyById(journeyId),
          getJourneyTimeline(journeyId),
        ]);
        setJourney(journeyData);
        setTimeline(Array.isArray(timelineData) ? timelineData : []);
      } catch (err) {
        setError(err?.message || 'Could not load journey details.');
      } finally {
        if (showSpinner) setLoading(false);
      }
    },
    [journeyId]
  );

  useEffect(() => {
    loadDetails({ showSpinner: true });
  }, [loadDetails]);

  const onRefresh = useCallback(async () => {
    setRefreshing(true);
    await loadDetails({ showSpinner: false });
    setRefreshing(false);
  }, [loadDetails]);

  if (loading) {
    return (
      <ScreenContainer>
        <LoadingView message="Loading journey details..." />
      </ScreenContainer>
    );
  }

  if (error) {
    return (
      <ScreenContainer>
        <ErrorView message={error} onRetry={() => loadDetails({ showSpinner: true })} />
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

  return (
    <ScreenContainer>
      <ScrollView
        contentContainerStyle={styles.content}
        refreshControl={
          <RefreshControl
            refreshing={refreshing}
            onRefresh={onRefresh}
            tintColor={colors.primary}
            colors={[colors.primary]}
          />
        }
      >
        <Card style={styles.summaryCard}>
          <View style={styles.summaryTop}>
            <Text style={styles.route}>{formatRoute(journey.route, journey.start, journey.destination)}</Text>
            <StatusBadge status={journey.status} />
          </View>
          <Text style={styles.meta}>{journey.start} to {journey.destination}</Text>
          <Text style={styles.meta}>Date: {formatDateTime(journey.createdAt)}</Text>
          <Text style={styles.meta}>ETA: {journey.etaMinutes} min</Text>
        </Card>

        <Text style={styles.sectionTitle}>Timeline</Text>

        {timeline.length === 0 ? (
          <EmptyView title="No events yet" message="This journey has no timeline events." />
        ) : (
          timeline.map((event, index) => {
            const tone = eventTone(event.eventType);
            const isSos = event.eventType === 'SOS';
            return (
              <View key={`${event.eventType}-${event.timestamp}-${index}`} style={styles.timelineRow}>
                <View style={styles.timelineRail}>
                  <View style={[styles.dot, { backgroundColor: tone, borderColor: tone }]} />
                  {index < timeline.length - 1 ? <View style={styles.line} /> : null}
                </View>
                <View style={[styles.eventCard, isSos && styles.eventCardSos]}>
                  <View style={styles.eventTop}>
                    <Text style={[styles.eventType, isSos && styles.eventTypeSos]}>{event.eventType}</Text>
                    <Text style={styles.eventTime}>{formatTime(event.timestamp)}</Text>
                  </View>
                  <Text style={styles.eventMeta}>{event.place || 'Unknown place'}</Text>
                  {event.note ? <Text style={styles.eventNote}>{event.note}</Text> : null}
                </View>
              </View>
            );
          })
        )}
      </ScrollView>
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  content: {
    paddingBottom: spacing.lg,
  },
  summaryCard: {
    marginBottom: spacing.lg,
  },
  summaryTop: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
    gap: spacing.sm,
    marginBottom: spacing.sm,
  },
  route: {
    flex: 1,
    color: colors.text,
    fontSize: typography.sizes.lg,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
    lineHeight: typography.lineHeights.lg,
  },
  meta: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
    lineHeight: typography.lineHeights.sm,
    marginTop: spacing.xs,
  },
  sectionTitle: {
    color: colors.text,
    fontSize: typography.sizes.md,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
    marginBottom: spacing.md,
  },
  timelineRow: {
    flexDirection: 'row',
    alignItems: 'stretch',
  },
  timelineRail: {
    width: 28,
    alignItems: 'center',
  },
  dot: {
    width: 12,
    height: 12,
    borderRadius: radius.pill,
    borderWidth: 1,
    marginTop: spacing.md,
  },
  line: {
    flex: 1,
    width: 1,
    backgroundColor: colors.border,
    marginTop: spacing.xs,
  },
  eventCard: {
    flex: 1,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: radius.card,
    padding: spacing.md,
    marginBottom: spacing.md,
    backgroundColor: colors.background,
  },
  eventCardSos: {
    borderColor: colors.danger,
    backgroundColor: colors.surface,
  },
  eventTop: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: spacing.sm,
    marginBottom: spacing.xs,
  },
  eventType: {
    flex: 1,
    color: colors.text,
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
  },
  eventTypeSos: {
    color: colors.danger,
  },
  eventTime: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  eventMeta: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  eventNote: {
    marginTop: spacing.xs,
    color: colors.text,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
});
