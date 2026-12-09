import { useEffect, useRef, useState } from 'react';
import { Modal, StyleSheet, Text, View } from 'react-native';
import { Button } from '../ui/Button';
import { colors } from '../../theme/colors';
import { radius, spacing } from '../../theme/spacing';
import { typography } from '../../theme/typography';

const DEFAULT_SECONDS = 20;

function formatCountdown(seconds) {
  const minutes = Math.floor(seconds / 60);
  const rest = seconds % 60;
  return `${minutes}:${String(rest).padStart(2, '0')}`;
}

/**
 * "Are you okay?" prompt with a visible countdown.
 * Yes -> IM_SAFE (onSafe), No / timeout -> SOS (onHelp).
 * Props: visible, onSafe, onHelp, countdownSeconds.
 */
export function SafetyCheckModal({ visible, onSafe, onHelp, countdownSeconds = DEFAULT_SECONDS }) {
  const [remaining, setRemaining] = useState(countdownSeconds);
  const timeoutFired = useRef(false);

  // Restart the countdown whenever the prompt opens.
  useEffect(() => {
    if (!visible) return undefined;

    timeoutFired.current = false;
    setRemaining(countdownSeconds);

    const id = setInterval(() => {
      setRemaining((value) => (value <= 1 ? 0 : value - 1));
    }, 1000);

    return () => clearInterval(id);
  }, [visible, countdownSeconds]);

  // No answer before the end of the countdown -> help.
  useEffect(() => {
    if (visible && remaining === 0 && !timeoutFired.current) {
      timeoutFired.current = true;
      onHelp?.();
    }
  }, [visible, remaining, onHelp]);

  return (
    <Modal visible={visible} transparent animationType="fade" onRequestClose={() => onHelp?.()}>
      <View style={styles.backdrop}>
        <View style={styles.card}>
          <Text style={styles.title}>Are you okay?</Text>
          <Text style={styles.countdown}>{formatCountdown(remaining)}</Text>
          <Text style={styles.subtitle}>Reply before the timer ends.</Text>

          <Button title="I'm safe" onPress={() => onSafe?.()} />
          <Button
            title="I need help"
            variant="outline"
            onPress={() => onHelp?.()}
            style={styles.help}
          />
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
    padding: spacing.lg,
  },
  card: {
    width: '100%',
    backgroundColor: colors.background,
    borderRadius: radius.card,
    padding: spacing.lg,
    gap: spacing.sm,
  },
  title: {
    color: colors.text,
    fontSize: typography.sizes.xl,
    fontWeight: typography.weights.semibold,
    textAlign: 'center',
    fontFamily: typography.family,
  },
  countdown: {
    color: colors.primary,
    fontSize: typography.sizes.huge,
    fontWeight: typography.weights.semibold,
    lineHeight: typography.lineHeights.huge,
    textAlign: 'center',
    fontFamily: typography.family,
  },
  subtitle: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    textAlign: 'center',
    marginBottom: spacing.sm,
    fontFamily: typography.family,
  },
  help: {
    marginTop: spacing.sm,
  },
});
