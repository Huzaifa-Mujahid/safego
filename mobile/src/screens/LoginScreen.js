import { useState } from 'react';
import { StyleSheet, Text, TextInput, View } from 'react-native';
import { Button } from '../components/ui/Button';
import { ScreenContainer } from '../components/ui/ScreenContainer';
import { useUser } from '../context/UserContext';
import { ROUTES } from '../navigation/routes';
import { colors } from '../theme/colors';
import { radius, sizes, spacing } from '../theme/spacing';
import { typography } from '../theme/typography';

export default function LoginScreen({ navigation }) {
  const { login } = useUser();
  const [name, setName] = useState('');

  const trimmed = name.trim();
  const canContinue = trimmed.length > 0;

  const handleContinue = () => {
    if (!canContinue) return;
    login(trimmed);
    navigation.replace(ROUTES.Main);
  };

  return (
    <ScreenContainer
      scroll
      edges={['top', 'left', 'right', 'bottom']}
      contentStyle={styles.content}
    >
      <View style={styles.header}>
        <Text style={styles.brand}>SafeGo</Text>
        <Text style={styles.title}>Welcome</Text>
        <Text style={styles.subtitle}>
          Enter your name to start a safe journey and share it with people you trust.
        </Text>
      </View>

      <View>
        <Text style={styles.label}>Your name</Text>
        <TextInput
          value={name}
          onChangeText={setName}
          placeholder="e.g. Ahmed Khan"
          placeholderTextColor={colors.textMuted}
          autoCapitalize="words"
          autoCorrect={false}
          returnKeyType="done"
          onSubmitEditing={handleContinue}
          style={styles.input}
        />
      </View>

      <Button title="Continue" onPress={handleContinue} disabled={!canContinue} />
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  content: {
    paddingTop: spacing.xxl,
    gap: spacing.xl,
  },
  header: {
    gap: spacing.sm,
  },
  brand: {
    color: colors.primary,
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.semibold,
    letterSpacing: 1,
    textTransform: 'uppercase',
    fontFamily: typography.family,
  },
  title: {
    color: colors.text,
    fontSize: typography.sizes.display,
    fontWeight: typography.weights.semibold,
    lineHeight: typography.lineHeights.display,
    fontFamily: typography.family,
  },
  subtitle: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    lineHeight: typography.lineHeights.sm,
    fontFamily: typography.family,
  },
  label: {
    color: colors.primary,
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.semibold,
    marginBottom: spacing.sm,
    fontFamily: typography.family,
  },
  input: {
    height: sizes.buttonHeight,
    backgroundColor: colors.surface,
    borderRadius: radius.field,
    borderWidth: 1,
    borderColor: colors.border,
    paddingHorizontal: spacing.md,
    color: colors.text,
    fontSize: typography.sizes.md,
    fontFamily: typography.family,
  },
});
