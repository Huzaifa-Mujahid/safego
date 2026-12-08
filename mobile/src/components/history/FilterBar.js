import { Pressable, StyleSheet, Text, TextInput, View } from 'react-native';
import { colors } from '../../theme/colors';
import { radius, spacing } from '../../theme/spacing';
import { typography } from '../../theme/typography';

const SORT_OPTIONS = [
  { value: 'newest', label: 'Newest' },
  { value: 'oldest', label: 'Oldest' },
];

export function FilterBar({
  sort,
  onSortChange,
  dateInput,
  onDateChange,
  onDateClear,
  dateError,
  placeInput,
  onPlaceChange,
}) {
  return (
    <View style={styles.container}>
      <Text style={styles.label}>Sort</Text>
      <View style={styles.sortRow}>
        {SORT_OPTIONS.map((option) => {
          const active = sort === option.value;
          return (
            <Pressable
              key={option.value}
              accessibilityRole="button"
              onPress={() => onSortChange(option.value)}
              style={[styles.sortButton, active && styles.sortButtonActive]}
            >
              <Text style={[styles.sortText, active && styles.sortTextActive]}>{option.label}</Text>
            </Pressable>
          );
        })}
      </View>

      <Text style={styles.label}>Date (yyyy-MM-dd)</Text>
      <View style={styles.dateRow}>
        <TextInput
          value={dateInput}
          onChangeText={onDateChange}
          placeholder="2026-12-07"
          placeholderTextColor={colors.textMuted}
          autoCapitalize="none"
          autoCorrect={false}
          style={styles.input}
        />
        {dateInput ? (
          <Pressable accessibilityRole="button" onPress={onDateClear} style={styles.clearButton}>
            <Text style={styles.clearText}>Clear</Text>
          </Pressable>
        ) : null}
      </View>
      {dateError ? <Text style={styles.error}>{dateError}</Text> : null}

      <Text style={styles.label}>Search place</Text>
      <TextInput
        value={placeInput}
        onChangeText={onPlaceChange}
        placeholder="Home, Uni, B..."
        placeholderTextColor={colors.textMuted}
        autoCapitalize="none"
        autoCorrect={false}
        style={styles.input}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    marginBottom: spacing.md,
  },
  label: {
    color: colors.text,
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.medium,
    fontFamily: typography.family,
    marginBottom: spacing.xs,
    marginTop: spacing.sm,
  },
  sortRow: {
    flexDirection: 'row',
    gap: spacing.sm,
  },
  sortButton: {
    flex: 1,
    minHeight: 44,
    borderRadius: radius.button,
    borderWidth: 1,
    borderColor: colors.border,
    backgroundColor: colors.background,
    alignItems: 'center',
    justifyContent: 'center',
  },
  sortButtonActive: {
    backgroundColor: colors.primary,
    borderColor: colors.primary,
  },
  sortText: {
    color: colors.primary,
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.medium,
    fontFamily: typography.family,
  },
  sortTextActive: {
    color: colors.textOnPrimary,
  },
  dateRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.sm,
  },
  input: {
    flex: 1,
    minHeight: 48,
    borderRadius: radius.field,
    borderWidth: 1,
    borderColor: colors.border,
    backgroundColor: colors.surface,
    paddingHorizontal: spacing.md,
    color: colors.text,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  clearButton: {
    minHeight: 48,
    paddingHorizontal: spacing.md,
    borderRadius: radius.field,
    borderWidth: 1,
    borderColor: colors.border,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.background,
  },
  clearText: {
    color: colors.primary,
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.medium,
    fontFamily: typography.family,
  },
  error: {
    marginTop: spacing.xs,
    color: colors.danger,
    fontSize: typography.sizes.xs,
    fontFamily: typography.family,
  },
});
