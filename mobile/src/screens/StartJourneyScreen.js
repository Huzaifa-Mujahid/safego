import { useCallback, useEffect, useState } from 'react';
import { Modal, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { Button } from '../components/ui/Button';
import { EmptyView } from '../components/ui/EmptyView';
import { ErrorView } from '../components/ui/ErrorView';
import { LoadingView } from '../components/ui/LoadingView';
import { ScreenContainer } from '../components/ui/ScreenContainer';
import { useUser } from '../context/UserContext';
import { ROUTES } from '../navigation/routes';
import { getPlaces, startJourney } from '../services/journeyApi';
import { colors } from '../theme/colors';
import { radius, sizes, spacing } from '../theme/spacing';
import { typography } from '../theme/typography';

function PlaceField({ label, value, placeholder, onPress }) {
  return (
    <View style={styles.fieldBlock}>
      <Text style={styles.label}>{label}</Text>
      <Pressable
        accessibilityRole="button"
        accessibilityLabel={`${label}: ${value || placeholder}`}
        onPress={onPress}
        style={({ pressed }) => [styles.field, pressed && styles.fieldPressed]}
      >
        <Text style={[styles.fieldText, !value && styles.placeholder]} numberOfLines={1}>
          {value || placeholder}
        </Text>
        <Text style={styles.chevron}>{'\u25BE'}</Text>
      </Pressable>
    </View>
  );
}

export default function StartJourneyScreen({ navigation }) {
  const { userId } = useUser();
  const [places, setPlaces] = useState([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [pickerFor, setPickerFor] = useState(null);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');

  const loadPlaces = useCallback(async () => {
    setLoading(true);
    setLoadError('');
    try {
      const data = await getPlaces();
      setPlaces(Array.isArray(data) ? data : []);
    } catch (err) {
      setLoadError(err?.message || 'Could not load places.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadPlaces();
  }, [loadPlaces]);

  const canFind = Boolean(from) && Boolean(to) && from !== to && !submitting;

  const swapPlaces = () => {
    setFrom(to);
    setTo(from);
  };

  const choosePlace = (place) => {
    if (pickerFor === 'from') setFrom(place);
    if (pickerFor === 'to') setTo(place);
    setPickerFor(null);
  };

  const handleFind = async () => {
    if (!canFind) return;
    setSubmitting(true);
    setError('');
    try {
      const journey = await startJourney(userId || 'U-1', from, to);
      navigation.navigate(ROUTES.RouteResult, { journey });
    } catch (err) {
      setError(err?.message || 'Could not start the journey.');
    } finally {
      setSubmitting(false);
    }
  };

  if (loading) {
    return (
      <ScreenContainer>
        <LoadingView message="Loading places..." />
      </ScreenContainer>
    );
  }

  if (loadError) {
    return (
      <ScreenContainer>
        <ErrorView message={loadError} onRetry={loadPlaces} />
      </ScreenContainer>
    );
  }

  if (places.length === 0) {
    return (
      <ScreenContainer>
        <EmptyView title="No places" message="The server returned no places." />
      </ScreenContainer>
    );
  }

  return (
    <ScreenContainer scroll>
      <Text style={styles.title}>New journey</Text>

      <PlaceField
        label="From"
        value={from}
        placeholder="Choose a starting place"
        onPress={() => setPickerFor('from')}
      />

      <Pressable
        accessibilityRole="button"
        accessibilityLabel="Swap start and destination"
        onPress={swapPlaces}
        style={styles.swap}
      >
        <Text style={styles.swapText}>{'\u21C5'} Swap</Text>
      </Pressable>

      <PlaceField
        label="Destination"
        value={to}
        placeholder="Choose a destination"
        onPress={() => setPickerFor('to')}
      />

      {error ? <Text style={styles.error}>{error}</Text> : null}

      <Button
        title="Find route"
        onPress={handleFind}
        disabled={!canFind}
        loading={submitting}
        style={styles.find}
      />

      <Modal
        visible={pickerFor !== null}
        transparent
        animationType="fade"
        onRequestClose={() => setPickerFor(null)}
      >
        <Pressable style={styles.backdrop} onPress={() => setPickerFor(null)}>
          <Pressable style={styles.sheet} onPress={() => {}}>
            <Text style={styles.sheetTitle}>Choose a place</Text>
            <ScrollView>
              {places.map((place) => (
                <Pressable
                  key={place}
                  accessibilityRole="button"
                  onPress={() => choosePlace(place)}
                  style={({ pressed }) => [styles.option, pressed && styles.optionPressed]}
                >
                  <Text style={styles.optionText}>{place}</Text>
                </Pressable>
              ))}
            </ScrollView>
          </Pressable>
        </Pressable>
      </Modal>
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  title: {
    color: colors.text,
    fontSize: typography.sizes.xxl,
    fontWeight: typography.weights.semibold,
    lineHeight: typography.lineHeights.xxl,
    marginBottom: spacing.lg,
    fontFamily: typography.family,
  },
  fieldBlock: {
    marginBottom: spacing.sm,
  },
  label: {
    color: colors.primary,
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.semibold,
    marginBottom: spacing.sm,
    fontFamily: typography.family,
  },
  field: {
    height: sizes.buttonHeight,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    backgroundColor: colors.surface,
    borderRadius: radius.field,
    borderWidth: 1,
    borderColor: colors.border,
    paddingHorizontal: spacing.md,
    gap: spacing.sm,
  },
  fieldPressed: {
    opacity: 0.8,
  },
  fieldText: {
    flex: 1,
    color: colors.text,
    fontSize: typography.sizes.md,
    fontFamily: typography.family,
  },
  placeholder: {
    color: colors.textMuted,
  },
  chevron: {
    color: colors.textMuted,
    fontSize: typography.sizes.md,
    fontFamily: typography.family,
  },
  swap: {
    alignSelf: 'flex-start',
    paddingVertical: spacing.sm,
    marginBottom: spacing.sm,
  },
  swapText: {
    color: colors.primary,
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.medium,
    fontFamily: typography.family,
  },
  error: {
    color: colors.danger,
    fontSize: typography.sizes.sm,
    marginBottom: spacing.sm,
    fontFamily: typography.family,
  },
  find: {
    marginTop: spacing.md,
  },
  backdrop: {
    flex: 1,
    backgroundColor: colors.overlay,
    justifyContent: 'flex-end',
  },
  sheet: {
    backgroundColor: colors.background,
    borderTopLeftRadius: radius.card,
    borderTopRightRadius: radius.card,
    padding: spacing.lg,
    maxHeight: '70%',
  },
  sheetTitle: {
    color: colors.text,
    fontSize: typography.sizes.lg,
    fontWeight: typography.weights.semibold,
    marginBottom: spacing.md,
    fontFamily: typography.family,
  },
  option: {
    paddingVertical: spacing.md,
    borderBottomWidth: 1,
    borderBottomColor: colors.border,
  },
  optionPressed: {
    opacity: 0.7,
  },
  optionText: {
    color: colors.text,
    fontSize: typography.sizes.md,
    fontFamily: typography.family,
  },
});
