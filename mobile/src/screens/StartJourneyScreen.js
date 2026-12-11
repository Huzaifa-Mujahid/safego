import { useCallback, useEffect, useRef, useState } from 'react';
import {
  ActivityIndicator,
  Modal,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { Button } from '../components/ui/Button';
import { ScreenContainer } from '../components/ui/ScreenContainer';
import { useUser } from '../context/UserContext';
import { ROUTES } from '../navigation/routes';
import { getCurrentPosition } from '../services/geo';
import { startJourney } from '../services/journeyApi';
import { reverseGeocode, searchPlaces } from '../services/placeApi';
import { colors } from '../theme/colors';
import { radius, sizes, spacing } from '../theme/spacing';
import { typography } from '../theme/typography';

// Typeahead is two-phase, like Google Maps:
//   150 ms -> built-in index (instant, no network)
//   650 ms -> OpenStreetMap results merged in
const LOCAL_DEBOUNCE_MS = 150;
const REMOTE_DEBOUNCE_MS = 650;

/**
 * Adds a readable name to a GPS point. The coordinates themselves are kept
 * exactly as read, so routing starts where the traveller really is.
 */
async function describePoint(point) {
  const base = {
    name: 'My location',
    label: `${point.lat.toFixed(5)}, ${point.lng.toFixed(5)}`,
    lat: point.lat,
    lng: point.lng,
  };

  try {
    const named = await reverseGeocode(point.lat, point.lng);
    if (named && named.name) {
      return { ...base, name: named.name, label: named.label || base.label };
    }
  } catch {
    // A name is a bonus; the coordinates are already usable.
  }

  return base;
}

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

/**
 * Search sheet for real places (built-in index + OpenStreetMap through our API).
 * Every suggestion carries lat/lng, which is what the router needs.
 * The built-in index answers on every keystroke, so the list is never blank
 * while the public geocoder is still answering.
 */
function PlacePicker({ visible, title, onClose, onSelect }) {
  const [query, setQuery] = useState('');
  const [results, setResults] = useState([]);
  const [searching, setSearching] = useState(false);
  const [locating, setLocating] = useState(false);
  const [error, setError] = useState('');

  const localId = useRef(0);
  const remoteId = useRef(0);
  const timers = useRef([]);
  const latestQuery = useRef('');

  const clearTimers = () => {
    timers.current.forEach((timer) => clearTimeout(timer));
    timers.current = [];
  };

  // Phase 1: the server's built-in landmark index. No network call.
  const loadLocal = useCallback(async (text) => {
    const id = ++localId.current;
    try {
      const data = await searchPlaces(text, 12, { local: true });
      if (id !== localId.current) return;
      const list = Array.isArray(data) ? data : [];
      if (list.length > 0) setResults(list);
    } catch {
      // The full search reports real errors; a typeahead miss is silent.
    }
  }, []);

  // Phase 2: OpenStreetMap matches, merged on the server.
  const loadRemote = useCallback(async (text) => {
    const id = ++remoteId.current;
    setSearching(true);
    setError('');

    try {
      const data = await searchPlaces(text, 8);
      if (id !== remoteId.current) return;
      setResults(Array.isArray(data) ? data : []);
    } catch (err) {
      if (id !== remoteId.current) return;
      setError(err?.message || 'Could not search places.');
    } finally {
      if (id === remoteId.current) setSearching(false);
    }
  }, []);

  const schedule = useCallback(
    (text) => {
      clearTimers();
      timers.current.push(setTimeout(() => loadLocal(text), LOCAL_DEBOUNCE_MS));
      timers.current.push(setTimeout(() => loadRemote(text), REMOTE_DEBOUNCE_MS));
    },
    [loadLocal, loadRemote]
  );

  useEffect(() => {
    if (!visible) return;
    clearTimers();
    latestQuery.current = '';
    setQuery('');
    setResults([]);
    setError('');
    loadRemote('');
  }, [visible, loadRemote]);

  useEffect(() => () => clearTimers(), []);

  const handleChange = (text) => {
    latestQuery.current = text;
    setQuery(text);
    schedule(text);
  };

  const handleUseLocation = async () => {
    setLocating(true);
    setError('');

    try {
      const point = await getCurrentPosition();
      onSelect(await describePoint(point));
    } catch (err) {
      setError(err?.message || 'Could not read your location.');
    } finally {
      setLocating(false);
    }
  };

  const showEmpty = !searching && results.length === 0 && !error;

  return (
    <Modal visible={visible} transparent animationType="fade" onRequestClose={onClose}>
      <Pressable style={styles.backdrop} onPress={onClose}>
        <Pressable style={styles.sheet} onPress={() => {}}>
          <Text style={styles.sheetTitle}>{title}</Text>

          <TextInput
            value={query}
            onChangeText={handleChange}
            placeholder="Search any place, e.g. Liberty Market Lahore"
            placeholderTextColor={colors.textMuted}
            style={styles.input}
            autoCorrect={false}
            autoCapitalize="none"
            autoFocus
          />

          <Pressable
            accessibilityRole="button"
            onPress={handleUseLocation}
            disabled={locating}
            style={({ pressed }) => [styles.locationRow, pressed && styles.optionPressed]}
          >
            <Text style={styles.locationText}>
              {locating ? 'Reading GPS...' : 'Use my current location'}
            </Text>
          </Pressable>

          {error ? (
            <View style={styles.errorRow}>
              <Text style={[styles.error, styles.errorFlex]}>{error}</Text>
              <Pressable
                accessibilityRole="button"
                onPress={() => loadRemote(latestQuery.current)}
                hitSlop={8}
              >
                <Text style={styles.retry}>Retry</Text>
              </Pressable>
            </View>
          ) : null}

          <ScrollView keyboardShouldPersistTaps="handled">
            {searching ? (
              <View style={styles.searchingRow}>
                <ActivityIndicator color={colors.primary} size="small" />
                <Text style={styles.searchingText}>
                  {results.length === 0 ? 'Searching OpenStreetMap...' : 'Updating results...'}
                </Text>
              </View>
            ) : null}

            {showEmpty ? (
              <Text style={styles.hint}>
                No places found for "{query.trim()}". Try a landmark, area or city name.
              </Text>
            ) : null}

            {results.map((place, index) => (
              <Pressable
                key={`${place.lat}-${place.lng}-${index}`}
                accessibilityRole="button"
                onPress={() => onSelect(place)}
                style={({ pressed }) => [styles.option, pressed && styles.optionPressed]}
              >
                <Text style={styles.optionText} numberOfLines={1}>
                  {place.name}
                </Text>
                <Text style={styles.optionLabel} numberOfLines={1}>
                  {place.label}
                </Text>
              </Pressable>
            ))}

            <Text style={styles.attribution}>Search data © OpenStreetMap contributors</Text>
          </ScrollView>
        </Pressable>
      </Pressable>
    </Modal>
  );
}

export default function StartJourneyScreen({ navigation }) {
  const { userId } = useUser();
  const [from, setFrom] = useState(null);
  const [to, setTo] = useState(null);
  const [pickerFor, setPickerFor] = useState(null);
  const [submitting, setSubmitting] = useState(false);
  const [locatingStart, setLocatingStart] = useState(false);
  const [error, setError] = useState('');

  // Like a taxi app: fill "From" with the current place as soon as the screen
  // opens. The traveller can still tap the field and pick something else.
  useEffect(() => {
    let active = true;
    setLocatingStart(true);

    (async () => {
      try {
        const point = await getCurrentPosition();
        const place = await describePoint(point);
        if (active) setFrom((current) => current ?? place);
      } catch {
        // Permission denied or no GPS: searching still works.
      } finally {
        if (active) setLocatingStart(false);
      }
    })();

    return () => {
      active = false;
    };
  }, []);

  const canFind = Boolean(from) && Boolean(to) && !submitting;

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

    // Never leave the search sheet mounted while the screen is navigated away.
    setPickerFor(null);
    setSubmitting(true);
    setError('');

    try {
      // Coordinates make the backend plan the route on real OSM road data.
      const journey = await startJourney(userId || 'U-1', from.name, to.name, from, to);
      navigation.navigate(ROUTES.RouteResult, { journey });
    } catch (err) {
      setError(err?.message || 'Could not plan the route.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <ScreenContainer scroll>
      <Text style={styles.title}>New journey</Text>

      <PlaceField
        label="From"
        value={from?.name || (locatingStart ? 'Finding your location...' : '')}
        placeholder="Search a starting place"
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
        value={to?.name}
        placeholder="Search a destination"
        onPress={() => setPickerFor('to')}
      />

      <Text style={styles.hint}>
        Real places from OpenStreetMap. The route follows real streets and is chosen by our
        Dijkstra shortest-path search.
      </Text>

      {error ? <Text style={styles.error}>{error}</Text> : null}

      <Button
        title="Find route"
        onPress={handleFind}
        disabled={!canFind}
        loading={submitting}
        style={styles.find}
      />

      <PlacePicker
        visible={pickerFor !== null}
        title={pickerFor === 'from' ? 'Choose a starting place' : 'Choose a destination'}
        onClose={() => setPickerFor(null)}
        onSelect={choosePlace}
      />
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
  hint: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    lineHeight: 20,
    marginTop: spacing.sm,
    marginBottom: spacing.sm,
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
    maxHeight: '80%',
  },
  sheetTitle: {
    color: colors.text,
    fontSize: typography.sizes.lg,
    fontWeight: typography.weights.semibold,
    marginBottom: spacing.md,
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
    marginBottom: spacing.sm,
  },
  locationRow: {
    paddingVertical: spacing.md,
    borderBottomWidth: 1,
    borderBottomColor: colors.border,
  },
  locationText: {
    color: colors.primary,
    fontSize: typography.sizes.md,
    fontWeight: typography.weights.medium,
    fontFamily: typography.family,
  },
  searchingRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.sm,
    paddingVertical: spacing.md,
  },
  searchingText: {
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
  },
  errorRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.sm,
    paddingVertical: spacing.sm,
  },
  errorFlex: {
    flex: 1,
    marginBottom: 0,
  },
  retry: {
    color: colors.primary,
    fontSize: typography.sizes.sm,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
  },
  attribution: {
    color: colors.textMuted,
    fontSize: typography.sizes.xs,
    textAlign: 'center',
    paddingVertical: spacing.md,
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
  optionLabel: {
    color: colors.textMuted,
    fontSize: typography.sizes.xs,
    marginTop: 2,
    fontFamily: typography.family,
  },
});
