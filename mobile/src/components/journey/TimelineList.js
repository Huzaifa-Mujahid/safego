import { StyleSheet, Text, View } from 'react-native';
import { colors } from '../../theme/colors';
import { radius, spacing } from '../../theme/spacing';
import { typography } from '../../theme/typography';

const EVENT_LABELS = {
  STARTED: 'Journey started',
  LOCATION_UPDATE: 'Location update',
  IM_SAFE: "I'm safe",
  SAFETY_CHECK: 'Safety check',
  DEVIATION: 'Route deviation',
  SOS: 'SOS',
  ARRIVED: 'Arrived',
};

function formatTime(value) {
  if (!value) return '--:--';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '--:--';
  return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', hour12: false });
}

function toneFor(eventType) {
  if (eventType === 'SOS') return colors.danger;
  if (eventType === 'DEVIATION' || eventType === 'SAFETY_CHECK') return colors.warning;
  return colors.primary;
}

/**
 * Vertical list of journey events in processing order (oldest at the top).
 * SOS rows are drawn stronger so they stand out.
 * Props: events (array of { eventType, place, note, timestamp }).
 */
export function TimelineList({ events = [] }) {
  if (!events.length) {
    return (
      <View style={styles.empty}>
        <Text style={styles.emptyText}>No events yet</Text>
      </View>
    );
  }

  return (
    <View>
      {events.map((event, index) => {
        const isSos = event.eventType === 'SOS';
        const tone = toneFor(event.eventType);

        return (
          <View key={`${event.eventType}-${event.timestamp}-${index}`} style={styles.row}>
            <View style={styles.rail}>
              <View
                style={[
                  styles.dot,
                  { borderColor: tone, backgroundColor: isSos ? tone : colors.background },
                ]}
              />
              {index < events.length - 1 ? <View style={styles.line} /> : null}
            </View>

            <View style={[styles.card, isSos && styles.cardSos]}>
              <View style={styles.top}>
                <Text style={[styles.label, isSos && styles.labelSos]}>
                  {EVENT_LABELS[event.eventType] || event.eventType}
                </Text>
                <Text style={styles.time}>{formatTime(event.timestamp)}</Text>
              </View>
              {event.place ? <Text style={styles.place}>{event.place}</Text> : null}
              {event.note ? <Text style={styles.note}>{event.note}</Text> : null}
            </View>
          </View>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  empty: {
    paddingVertical: spacing.lg,
    alignItems: 'center',
  },
  emptyText: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  row: {
    flexDirection: 'row',
    alignItems: 'stretch',
  },
  rail: {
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
  card: {
    flex: 1,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: radius.card,
    padding: spacing.md,
    marginBottom: spacing.md,
    backgroundColor: colors.background,
  },
  cardSos: {
    borderColor: colors.danger,
    backgroundColor: colors.surface,
  },
  top: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: spacing.sm,
    marginBottom: spacing.xs,
  },
  label: {
    flex: 1,
    color: colors.text,
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
  },
  labelSos: {
    color: colors.danger,
  },
  time: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  place: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  note: {
    marginTop: spacing.xs,
    color: colors.text,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
});
