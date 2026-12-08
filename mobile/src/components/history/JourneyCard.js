import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Card } from '../ui/Card';
import { StatusBadge } from './StatusBadge';
import { colors } from '../../theme/colors';
import { spacing } from '../../theme/spacing';
import { typography } from '../../theme/typography';

function formatDateTime(value) {
  if (!value) return 'Unknown time';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return String(value);
  return date.toLocaleString();
}

function formatRoute(route, start, destination) {
  if (Array.isArray(route) && route.length > 0) return route.join(' > ');
  return `${start} > ${destination}`;
}

export function JourneyCard({ journey, onPress }) {
  return (
    <Pressable
      accessibilityRole="button"
      onPress={() => onPress?.(journey)}
      style={({ pressed }) => [pressed && styles.pressed]}
    >
      <Card style={styles.card}>
        <View style={styles.topRow}>
          <Text style={styles.route} numberOfLines={2}>
            {formatRoute(journey.route, journey.start, journey.destination)}
          </Text>
          <StatusBadge status={journey.status} />
        </View>

        <Text style={styles.meta}>{journey.start} to {journey.destination}</Text>
        <Text style={styles.meta}>{formatDateTime(journey.createdAt)}</Text>
        <Text style={styles.meta}>ETA: {journey.etaMinutes} min</Text>
      </Card>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  pressed: {
    opacity: 0.85,
  },
  card: {
    marginBottom: spacing.md,
  },
  topRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
    gap: spacing.sm,
    marginBottom: spacing.sm,
  },
  route: {
    flex: 1,
    color: colors.text,
    fontSize: typography.sizes.md,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
    lineHeight: typography.lineHeights.md,
  },
  meta: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
    lineHeight: typography.lineHeights.sm,
    marginTop: spacing.xs,
  },
});
