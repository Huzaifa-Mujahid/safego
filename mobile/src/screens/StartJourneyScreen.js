import { StyleSheet, Text } from 'react-native';
import { ScreenContainer } from '../components/ui/ScreenContainer';
import { colors } from '../theme/colors';
import { typography } from '../theme/typography';

// Placeholder - implemented in Phase A by Aliyan.
export default function StartJourneyScreen() {
  return (
    <ScreenContainer contentStyle={styles.content}>
      <Text style={styles.name}>StartJourneyScreen</Text>
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  content: { alignItems: 'center', justifyContent: 'center' },
  name: {
    color: colors.primary,
    fontSize: typography.sizes.lg,
    fontWeight: typography.weights.semibold,
  },
});
