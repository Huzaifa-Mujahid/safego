import { ActivityIndicator, Pressable, StyleSheet, Text, View } from 'react-native';
import { colors } from '../../theme/colors';
import { radius, spacing } from '../../theme/spacing';
import { typography } from '../../theme/typography';

/**
 * Big round SOS button with the helper text from the design.
 * Props: onPress, disabled, loading.
 */
export function SosButton({ onPress, disabled = false, loading = false }) {
  const isDisabled = disabled || loading;

  return (
    <View style={styles.wrapper}>
      <Pressable
        accessibilityRole="button"
        accessibilityLabel="Send SOS"
        accessibilityState={{ disabled: isDisabled, busy: loading }}
        onPress={isDisabled ? undefined : onPress}
        style={({ pressed }) => [
          styles.button,
          pressed && !isDisabled && styles.pressed,
          isDisabled && styles.disabled,
        ]}
      >
        {loading ? (
          <ActivityIndicator color={colors.textOnPrimary} />
        ) : (
          <Text style={styles.label}>SOS</Text>
        )}
      </Pressable>
      <Text style={styles.hint}>Tap SOS to request help</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  wrapper: {
    alignItems: 'center',
    gap: spacing.xs,
  },
  button: {
    width: 96,
    height: 96,
    borderRadius: radius.pill,
    backgroundColor: colors.danger,
    alignItems: 'center',
    justifyContent: 'center',
  },
  pressed: {
    opacity: 0.85,
  },
  disabled: {
    opacity: 0.5,
  },
  label: {
    color: colors.textOnPrimary,
    fontSize: typography.sizes.lg,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
  },
  hint: {
    color: colors.textMuted,
    fontSize: typography.sizes.xs,
    fontFamily: typography.family,
  },
});
