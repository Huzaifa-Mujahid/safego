import { useState } from 'react';
import { ActivityIndicator, Image, Pressable, StyleSheet, Text, View } from 'react-native';
import { Card } from '../ui/Card';
import { chartUrl } from '../../services/http';
import { colors } from '../../theme/colors';
import { radius, spacing } from '../../theme/spacing';
import { typography } from '../../theme/typography';

// Charts are produced at 800x600 by the Python analysis job.
const CHART_ASPECT_RATIO = 4 / 3;

/**
 * One chart block: title above, image below. Tap opens the full-screen modal.
 * Props: chart ({ name, title, url }), width (image width), onPress.
 */
export function ChartCard({ chart, width, onPress }) {
  const [loading, setLoading] = useState(true);
  const [failed, setFailed] = useState(false);

  const uri = chartUrl(chart?.url);
  const title = chart?.title || chart?.name || 'Chart';

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={`Open chart ${title}`}
      onPress={() => onPress?.(chart)}
      style={({ pressed }) => [pressed && styles.pressed]}
    >
      <Card style={styles.card}>
        <Text style={styles.title} numberOfLines={2}>
          {title}
        </Text>

        <View style={[styles.frame, { width, height: width / CHART_ASPECT_RATIO }]}>
          {uri ? (
            <Image
              source={{ uri }}
              style={styles.image}
              resizeMode="contain"
              onLoadStart={() => setLoading(true)}
              onLoadEnd={() => setLoading(false)}
              onError={() => {
                setFailed(true);
                setLoading(false);
              }}
              accessibilityLabel={title}
            />
          ) : null}

          {loading && !failed ? (
            <View style={styles.overlay}>
              <ActivityIndicator color={colors.primary} />
            </View>
          ) : null}

          {failed ? (
            <View style={styles.overlay}>
              <Text style={styles.error}>Could not load this chart.</Text>
            </View>
          ) : null}
        </View>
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
  title: {
    color: colors.text,
    fontSize: typography.sizes.md,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
    lineHeight: typography.lineHeights.md,
    marginBottom: spacing.sm,
  },
  frame: {
    borderRadius: radius.card,
    backgroundColor: colors.background,
    borderWidth: 1,
    borderColor: colors.border,
    alignItems: 'center',
    justifyContent: 'center',
    overflow: 'hidden',
  },
  image: {
    width: '100%',
    height: '100%',
  },
  overlay: {
    ...StyleSheet.absoluteFillObject,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.surface,
    padding: spacing.sm,
  },
  error: {
    color: colors.danger,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
    textAlign: 'center',
  },
});
