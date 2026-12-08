import { useEffect, useState } from 'react';
import {
  ActivityIndicator,
  Image,
  Modal,
  Pressable,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { chartUrl } from '../../services/http';
import { colors } from '../../theme/colors';
import { radius, spacing } from '../../theme/spacing';
import { typography } from '../../theme/typography';

const CHART_ASPECT_RATIO = 4 / 3;

/**
 * Full-screen chart viewer with a close button.
 * Props: visible, chart ({ name, title, url }) | null, onClose.
 */
export function ChartModal({ visible, chart, onClose }) {
  const [loading, setLoading] = useState(true);
  const [failed, setFailed] = useState(false);

  const uri = chartUrl(chart?.url);
  const title = chart?.title || chart?.name || 'Chart';

  // Reset image state every time a different chart is opened.
  useEffect(() => {
    setLoading(Boolean(uri));
    setFailed(false);
  }, [uri]);

  return (
    <Modal
      visible={visible}
      transparent
      animationType="fade"
      onRequestClose={onClose}
      statusBarTranslucent
    >
      <View style={styles.backdrop}>
        <View style={styles.panel}>
          <View style={styles.headerRow}>
            <Text style={styles.title} numberOfLines={2}>
              {title}
            </Text>
            <Pressable
              accessibilityRole="button"
              accessibilityLabel="Close chart"
              onPress={onClose}
              style={styles.closeButton}
            >
              <Text style={styles.closeText}>Close</Text>
            </Pressable>
          </View>

          <View style={styles.frame}>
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
                <ActivityIndicator size="large" color={colors.primary} />
              </View>
            ) : null}

            {failed ? (
              <View style={styles.overlay}>
                <Text style={styles.error}>Could not load this chart.</Text>
              </View>
            ) : null}
          </View>
        </View>
      </View>
    </Modal>
  );
}

const styles = StyleSheet.create({
  backdrop: {
    flex: 1,
    backgroundColor: colors.overlay,
    alignItems: 'center',
    justifyContent: 'center',
    padding: spacing.md,
  },
  panel: {
    width: '100%',
    maxWidth: 720,
    backgroundColor: colors.background,
    borderRadius: radius.card,
    padding: spacing.md,
  },
  headerRow: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    justifyContent: 'space-between',
    gap: spacing.sm,
    marginBottom: spacing.sm,
  },
  title: {
    flex: 1,
    color: colors.text,
    fontSize: typography.sizes.md,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
    lineHeight: typography.lineHeights.md,
  },
  closeButton: {
    minHeight: 44,
    paddingHorizontal: spacing.md,
    borderRadius: radius.button,
    borderWidth: 1,
    borderColor: colors.primary,
    alignItems: 'center',
    justifyContent: 'center',
  },
  closeText: {
    color: colors.primary,
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.medium,
    fontFamily: typography.family,
  },
  frame: {
    width: '100%',
    aspectRatio: CHART_ASPECT_RATIO,
    borderRadius: radius.card,
    backgroundColor: colors.surface,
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
