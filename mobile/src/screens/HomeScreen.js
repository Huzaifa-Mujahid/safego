import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Button } from '../components/ui/Button';
import { Card } from '../components/ui/Card';
import { ScreenContainer } from '../components/ui/ScreenContainer';
import { useUser } from '../context/UserContext';
import { ROUTES } from '../navigation/routes';
import { colors } from '../theme/colors';
import { spacing } from '../theme/spacing';
import { typography } from '../theme/typography';

function Shortcut({ title, subtitle, onPress }) {
  return (
    <Pressable
      accessibilityRole="button"
      onPress={onPress}
      style={({ pressed }) => [styles.shortcut, pressed && styles.shortcutPressed]}
    >
      <View style={styles.shortcutText}>
        <Text style={styles.shortcutTitle}>{title}</Text>
        <Text style={styles.shortcutSubtitle}>{subtitle}</Text>
      </View>
      <Text style={styles.chevron}>{'>'}</Text>
    </Pressable>
  );
}

export default function HomeScreen({ navigation }) {
  const { name, logout } = useUser();

  const handleLogout = () => {
    logout();
    const parent = navigation.getParent();
    if (parent) {
      parent.reset({ index: 0, routes: [{ name: ROUTES.Login }] });
    } else {
      navigation.navigate(ROUTES.Login);
    }
  };

  return (
    <ScreenContainer scroll>
      <View style={styles.header}>
        <Text style={styles.greeting}>Hi{name ? `, ${name}` : ' there'}</Text>
        <Text style={styles.title}>Where are you going?</Text>
      </View>

      <Card style={styles.hero}>
        <Text style={styles.heroText}>Share your route with trusted contacts.</Text>
        <Button
          title={'Start a journey  \u2192'}
          onPress={() => navigation.navigate(ROUTES.StartJourney)}
        />
      </Card>

      <Text style={styles.sectionTitle}>Shortcuts</Text>

      <Shortcut
        title="Journey history"
        subtitle="See your past journeys and timelines"
        onPress={() => navigation.navigate(ROUTES.History)}
      />
      <Shortcut
        title="Dashboard"
        subtitle="Charts and insights from all journeys"
        onPress={() => navigation.navigate(ROUTES.Dashboard)}
      />

      <Button
        title="Log out"
        variant="outline"
        onPress={handleLogout}
        style={styles.logout}
      />
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  header: {
    marginBottom: spacing.lg,
    gap: spacing.xs,
  },
  greeting: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  title: {
    color: colors.text,
    fontSize: typography.sizes.xxl,
    fontWeight: typography.weights.semibold,
    lineHeight: typography.lineHeights.xxl,
    fontFamily: typography.family,
  },
  hero: {
    gap: spacing.md,
    marginBottom: spacing.xl,
  },
  heroText: {
    color: colors.textMuted,
    fontSize: typography.sizes.md,
    lineHeight: typography.lineHeights.md,
    fontFamily: typography.family,
  },
  sectionTitle: {
    color: colors.text,
    fontSize: typography.sizes.md,
    fontWeight: typography.weights.semibold,
    marginBottom: spacing.sm,
    fontFamily: typography.family,
  },
  shortcut: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingVertical: spacing.md,
    borderBottomWidth: 1,
    borderBottomColor: colors.border,
    gap: spacing.sm,
  },
  shortcutPressed: {
    opacity: 0.7,
  },
  shortcutText: {
    flex: 1,
    gap: spacing.xs,
  },
  shortcutTitle: {
    color: colors.text,
    fontSize: typography.sizes.md,
    fontWeight: typography.weights.medium,
    fontFamily: typography.family,
  },
  shortcutSubtitle: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  chevron: {
    color: colors.textMuted,
    fontSize: typography.sizes.lg,
    fontFamily: typography.family,
  },
  logout: {
    marginTop: spacing.xl,
  },
});
