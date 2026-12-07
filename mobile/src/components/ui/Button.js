import { ActivityIndicator, Pressable, StyleSheet, Text } from 'react-native';
import { colors } from '../../theme/colors';
import { radius, sizes, spacing } from '../../theme/spacing';
import { typography } from '../../theme/typography';

// Three button styles from the design: primary (navy), secondary (light fill), outline.
const VARIANTS = {
  primary: { background: colors.primary, border: colors.primary, text: colors.textOnPrimary },
  secondary: { background: colors.surface, border: colors.surface, text: colors.primary },
  outline: { background: colors.background, border: colors.primary, text: colors.primary },
};

/**
 * Full-width themed button.
 * Props: title, onPress, variant, disabled, loading, style.
 */
export function Button({ title, onPress, variant = 'primary', disabled = false, loading = false, style }) {
  const palette = VARIANTS[variant] ?? VARIANTS.primary;
  const isDisabled = disabled || loading;

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityState={{ disabled: isDisabled, busy: loading }}
      onPress={isDisabled ? undefined : onPress}
      style={({ pressed }) => [
        styles.base,
        { backgroundColor: palette.background, borderColor: palette.border },
        pressed && !isDisabled && styles.pressed,
        isDisabled && styles.disabled,
        style,
      ]}
    >
      {loading ? (
        <ActivityIndicator color={palette.text} />
      ) : (
        <Text style={[styles.label, { color: palette.text }]} numberOfLines={1}>
          {title}
        </Text>
      )}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  base: {
    height: sizes.buttonHeight,
    borderRadius: radius.button,
    borderWidth: 1,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: spacing.md,
  },
  pressed: {
    opacity: 0.85,
  },
  disabled: {
    opacity: 0.5,
  },
  label: {
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.medium,
    fontFamily: typography.family,
  },
});
