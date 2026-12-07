import { StyleSheet, Text, View } from 'react-native';
import { colors } from '../../theme/colors';
import { spacing } from '../../theme/spacing';
import { typography } from '../../theme/typography';
import { Button } from './Button';

/**
 * Centered error message with a retry button.
 * Props: message, onRetry, retryLabel.
 */
export function ErrorView({ message = 'Something went wrong.', onRetry, retryLabel = 'Try again' }) {
  return (
    <View style={styles.container}>
      <Text style={styles.title}>Oops</Text>
      <Text style={styles.message}>{message}</Text>
      {onRetry ? (
        <Button title={retryLabel} onPress={onRetry} variant="secondary" style={styles.button} />
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    padding: spacing.lg,
  },
  title: {
    color: colors.text,
    fontSize: typography.sizes.lg,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
    marginBottom: spacing.sm,
  },
  message: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
    textAlign: 'center',
  },
  button: {
    marginTop: spacing.lg,
    minWidth: 160,
  },
});
