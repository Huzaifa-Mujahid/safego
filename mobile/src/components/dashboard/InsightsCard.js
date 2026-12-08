import { StyleSheet, Text, View } from 'react-native';
import { Card } from '../ui/Card';
import { colors } from '../../theme/colors';
import { spacing } from '../../theme/spacing';
import { typography } from '../../theme/typography';

/**
 * "Key insights" block listing the strings produced by the analysis job.
 * Props: insights (string[]).
 */
export function InsightsCard({ insights = [] }) {
  if (!insights.length) return null;

  return (
    <Card style={styles.card}>
      <Text style={styles.title}>Key insights</Text>
      {insights.map((insight, index) => (
        <View key={`${index}-${insight}`} style={styles.row}>
          <Text style={styles.bullet}>{'\u2022'}</Text>
          <Text style={styles.text}>{insight}</Text>
        </View>
      ))}
    </Card>
  );
}

const styles = StyleSheet.create({
  card: {
    marginBottom: spacing.md,
  },
  title: {
    color: colors.text,
    fontSize: typography.sizes.md,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
    lineHeight: typography.lineHeights.md,
    marginBottom: spacing.sm,
  },
  row: {
    flexDirection: 'row',
    gap: spacing.sm,
    marginTop: spacing.xs,
  },
  bullet: {
    color: colors.primary,
    fontSize: typography.sizes.md,
    fontFamily: typography.family,
    lineHeight: typography.lineHeights.md,
  },
  text: {
    flex: 1,
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
    lineHeight: typography.lineHeights.sm,
  },
});
