import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { RealMap } from '../components/journey/RealMap';
import { RouteMap } from '../components/journey/RouteMap';
import { Button } from '../components/ui/Button';
import { Card } from '../components/ui/Card';
import { EmptyView } from '../components/ui/EmptyView';
import { ScreenContainer } from '../components/ui/ScreenContainer';
import { useJourney } from '../context/JourneyContext';
import { ROUTES } from '../navigation/routes';
import { sendEvent } from '../services/journeyApi';
import { colors } from '../theme/colors';
import { radius, spacing } from '../theme/spacing';
import { typography } from '../theme/typography';

function MetaRow({ label, value }) {
  return (
    <View style={styles.metaRow}>
      <Text style={styles.metaLabel}>{label}</Text>
      <Text style={styles.metaValue} numberOfLines={1}>
        {value}
      </Text>
    </View>
  );
}

export default function RouteResultScreen({ route, navigation }) {
  const journey = route?.params?.journey;
  const { setActiveJourney } = useJourney();
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');

  if (!journey) {
    return (
      <ScreenContainer>
        <EmptyView title="No journey" message="Start a journey first." />
      </ScreenContainer>
    );
  }

  const geometry = Array.isArray(journey.geometry) ? journey.geometry : [];
  const hasRealMap = geometry.length > 1;

  const handleStart = async () => {
    setSubmitting(true);
    setError('');
    try {
      setActiveJourney(journey);
      await sendEvent(journey.id, 'STARTED');
      navigation.navigate(ROUTES.ActiveJourney, { journeyId: journey.id });
    } catch (err) {
      setError(err?.message || 'Could not start the journey.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <ScreenContainer scroll>
      <Card style={styles.etaCard}>
        <Text style={styles.eta}>{journey.etaMinutes} min</Text>
        <Text style={styles.etaLabel}>
          {hasRealMap ? 'Estimated walking time' : 'Estimated travel time'}
        </Text>
      </Card>

      <View style={styles.map}>
        {hasRealMap ? (
          <RealMap route={geometry} height={220} />
        ) : (
          <RouteMap route={journey.route} />
        )}
      </View>

      <Card style={styles.metaCard}>
        <MetaRow label="From" value={journey.start} />
        <View style={styles.divider} />
        <MetaRow label="To" value={journey.destination} />
        {journey.distanceMeters > 0 ? (
          <>
            <View style={styles.divider} />
            <MetaRow
              label="Distance"
              value={`${(journey.distanceMeters / 1000).toFixed(2)} km`}
            />
          </>
        ) : null}
      </Card>

      {error ? <Text style={styles.error}>{error}</Text> : null}

      <Button title="Start journey" onPress={handleStart} loading={submitting} />
      <Button
        title="Back"
        variant="outline"
        onPress={() => navigation.goBack()}
        style={styles.back}
      />
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  etaCard: {
    marginBottom: spacing.lg,
    gap: spacing.xs,
  },
  eta: {
    color: colors.primary,
    fontSize: typography.sizes.huge,
    fontWeight: typography.weights.semibold,
    lineHeight: typography.lineHeights.huge,
    fontFamily: typography.family,
  },
  etaLabel: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  map: {
    backgroundColor: colors.surface,
    borderRadius: radius.card,
    paddingVertical: spacing.md,
    marginBottom: spacing.lg,
  },
  metaCard: {
    marginBottom: spacing.lg,
  },
  metaRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: spacing.md,
    paddingVertical: spacing.xs,
  },
  metaLabel: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  metaValue: {
    flex: 1,
    textAlign: 'right',
    color: colors.text,
    fontSize: typography.sizes.md,
    fontWeight: typography.weights.medium,
    fontFamily: typography.family,
  },
  divider: {
    height: 1,
    backgroundColor: colors.border,
    marginVertical: spacing.xs,
  },
  error: {
    color: colors.danger,
    fontSize: typography.sizes.sm,
    marginBottom: spacing.sm,
    fontFamily: typography.family,
  },
  back: {
    marginTop: spacing.md,
  },
});
