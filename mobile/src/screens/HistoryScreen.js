import { useCallback, useEffect, useState } from 'react';
import { FlatList, RefreshControl, StyleSheet, View } from 'react-native';
import { EmptyView } from '../components/ui/EmptyView';
import { ErrorView } from '../components/ui/ErrorView';
import { LoadingView } from '../components/ui/LoadingView';
import { ScreenContainer } from '../components/ui/ScreenContainer';
import { FilterBar } from '../components/history/FilterBar';
import { JourneyCard } from '../components/history/JourneyCard';
import { ROUTES } from '../navigation/routes';
import { getHistory } from '../services/historyApi';
import { colors } from '../theme/colors';
import { spacing } from '../theme/spacing';

// UserContext is not present on this branch yet. Use a temporary user id for now.
const TEMP_USER_ID = 'U-1';
const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/;

function isValidDateInput(value) {
  if (!value) return true;
  if (!DATE_PATTERN.test(value)) return false;
  const [year, month, day] = value.split('-').map(Number);
  const date = new Date(Date.UTC(year, month - 1, day));
  return (
    date.getUTCFullYear() === year &&
    date.getUTCMonth() === month - 1 &&
    date.getUTCDate() === day
  );
}

export default function HistoryScreen({ navigation }) {
  const [journeys, setJourneys] = useState([]);
  const [sort, setSort] = useState('newest');
  const [dateInput, setDateInput] = useState('');
  const [dateFilter, setDateFilter] = useState('');
  const [dateError, setDateError] = useState('');
  const [placeInput, setPlaceInput] = useState('');
  const [placeFilter, setPlaceFilter] = useState('');
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    const timer = setTimeout(() => {
      setPlaceFilter(placeInput.trim());
    }, 400);
    return () => clearTimeout(timer);
  }, [placeInput]);

  const loadHistory = useCallback(
    async ({ showSpinner = true } = {}) => {
      if (showSpinner) setLoading(true);
      setError('');
      try {
        const data = await getHistory({
          userId: TEMP_USER_ID,
          sort,
          date: dateFilter,
          place: placeFilter,
        });
        setJourneys(Array.isArray(data) ? data : []);
      } catch (err) {
        setError(err?.message || 'Could not load journeys.');
      } finally {
        if (showSpinner) setLoading(false);
      }
    },
    [sort, dateFilter, placeFilter]
  );

  useEffect(() => {
    loadHistory({ showSpinner: true });
  }, [loadHistory]);

  const onRefresh = useCallback(async () => {
    setRefreshing(true);
    await loadHistory({ showSpinner: false });
    setRefreshing(false);
  }, [loadHistory]);

  const handleDateChange = (value) => {
    const trimmed = value.trim();
    setDateInput(value);
    if (!trimmed) {
      setDateFilter('');
      setDateError('');
      return;
    }
    if (isValidDateInput(trimmed)) {
      setDateFilter(trimmed);
      setDateError('');
      return;
    }
    setDateFilter('');
    setDateError('Use yyyy-MM-dd, for example 2026-12-07.');
  };

  const clearDate = () => {
    setDateInput('');
    setDateFilter('');
    setDateError('');
  };

  const openJourney = (journey) => {
    navigation.navigate(ROUTES.JourneyDetail, { journeyId: journey.id });
  };

  if (loading) {
    return (
      <ScreenContainer>
        <LoadingView message="Loading journeys..." />
      </ScreenContainer>
    );
  }

  if (error) {
    return (
      <ScreenContainer>
        <ErrorView message={error} onRetry={() => loadHistory({ showSpinner: true })} />
      </ScreenContainer>
    );
  }

  return (
    <ScreenContainer>
      <FlatList
        data={journeys}
        keyExtractor={(item) => item.id}
        renderItem={({ item }) => <JourneyCard journey={item} onPress={openJourney} />}
        contentContainerStyle={styles.listContent}
        refreshControl={
          <RefreshControl
            refreshing={refreshing}
            onRefresh={onRefresh}
            tintColor={colors.primary}
            colors={[colors.primary]}
          />
        }
        ListHeaderComponent={
          <View style={styles.header}>
            <FilterBar
              sort={sort}
              onSortChange={setSort}
              dateInput={dateInput}
              onDateChange={handleDateChange}
              onDateClear={clearDate}
              dateError={dateError}
              placeInput={placeInput}
              onPlaceChange={setPlaceInput}
            />
          </View>
        }
        ListEmptyComponent={
          <EmptyView
            title="No journeys found"
            message="No journeys found for these filters"
          />
        }
      />
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  listContent: {
    paddingBottom: spacing.lg,
    flexGrow: 1,
  },
  header: {
    marginBottom: spacing.sm,
  },
});
