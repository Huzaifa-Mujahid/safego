import { ScrollView, StyleSheet, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { colors } from '../../theme/colors';
import { sizes, spacing } from '../../theme/spacing';

/**
 * Standard screen wrapper: white background, side gutters and safe-area padding.
 * Props: children, scroll (wrap content in a ScrollView), contentStyle, style, edges.
 * Screens inside a navigation header do not need the top edge (the header covers it).
 */
export function ScreenContainer({
  children,
  scroll = false,
  contentStyle,
  style,
  edges = ['left', 'right', 'bottom'],
}) {
  return (
    <SafeAreaView style={[styles.safe, style]} edges={edges}>
      {scroll ? (
        <ScrollView
          contentContainerStyle={[styles.content, contentStyle]}
          keyboardShouldPersistTaps="handled"
        >
          {children}
        </ScrollView>
      ) : (
        <View style={[styles.content, styles.fill, contentStyle]}>{children}</View>
      )}
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: {
    flex: 1,
    backgroundColor: colors.background,
  },
  content: {
    paddingHorizontal: sizes.screenPadding,
    paddingVertical: spacing.md,
  },
  fill: {
    flex: 1,
  },
});
