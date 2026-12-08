import { useCallback, useEffect, useState } from 'react';
import {
  RefreshControl,
  ScrollView,
  StyleSheet,
  Text,
  View,
  useWindowDimensions,
} from 'react-native';
import { EmptyView } from '../components/ui/EmptyView';
import { ErrorView } from '../components/ui/ErrorView';
import { LoadingView } from '../components/ui/LoadingView';
import { ScreenContainer } from '../components/ui/ScreenContainer';
import { ChartCard } from '../components/dashboard/ChartCard';
import { ChartModal } from '../components/dashboard/ChartModal';
import { InsightsCard } from '../components/dashboard/InsightsCard';
import { getDashboard } from '../services/dashboardApi';
import { colors } from '../theme/colors';
import { sizes, spacing } from '../theme/spacing';
import { typography } from '../theme/typography';

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

function pad(value) {
  return String(value).padStart(2, '0');
}

// "5 Dec 2026, 10:30" as required by the dashboard spec.
function formatGeneratedAt(value) {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  return `${date.getDate()} ${MONTHS[date.getMonth()]} ${date.getFullYear()}, ${pad(
    date.getHours()
  )}:${pad(date.getMinutes())}`;
}

export default function DashboardScreen() {
  const { width: windowWidth } = useWindowDimensions();
  const [dashboard, setDashboard] = useState(null);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState('');
  const [selectedChart, setSelectedChart] = useState(null);

  const loadDashboard = useCallback(async ({ showSpinner = true } = {}) => {
    if (showSpinner) setLoading(true);
    setError('');
    try {
      const data = await getDashboard();
      setDashboard(data);
    } catch (err) {
      setError(err?.message || 'Could not load the dashboard.');
    } finally {
      if (showSpinner) setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadDashboard({ showSpinner: true });
  }, [loadDashboard]);

  const onRefresh = useCallback(async () => {
    setRefreshing(true);
    await loadDashboard({ showSpinner: false });
    setRefreshing(false);
  }, [loadDashboard]);

  if (loading) {
    return (
      <ScreenContainer>
        <LoadingView message="Loading dashboard..." />
      </ScreenContainer>
    );
  }

  if (error) {
    return (
      <ScreenContainer>
        <ErrorView message={error} onRetry={() => loadDashboard({ showSpinner: true })} />
      </ScreenContainer>
    );
  }

  const insights = dashboard?.insights ?? [];
  const charts = dashboard?.charts ?? [];
  const generatedLabel = formatGeneratedAt(dashboard?.generatedAt);
  // Card padding is applied on both sides, so remove it from the available width.
  const imageWidth = Math.max(0, windowWidth - sizes.screenPadding * 2 - spacing.md * 2);

  return (
    <ScreenContainer>
      <ScrollView
        contentContainerStyle={styles.content}
        refreshControl={
          <RefreshControl
            refreshing={refreshing}
            onRefresh={onRefresh}
            tintColor={colors.primary}
            colors={[colors.primary]}
          />
        }
      >
        <View style={styles.header}>
          <Text style={styles.title}>Dashboard</Text>
          <Text style={styles.updated}>
            {generatedLabel ? `Last updated: ${generatedLabel}` : 'No analysis yet'}
          </Text>
        </View>

        <InsightsCard insights={insights} />

        {charts.length ? (
          charts.map((chart, index) => (
            <ChartCard
              key={`${chart?.name || 'chart'}-${index}`}
              chart={chart}
              width={imageWidth}
              onPress={setSelectedChart}
            />
          ))
        ) : (
          <EmptyView title="No charts yet" message="Ask the team to run the analysis." />
        )}
      </ScrollView>

      <ChartModal
        visible={Boolean(selectedChart)}
        chart={selectedChart}
        onClose={() => setSelectedChart(null)}
      />
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  content: {
    flexGrow: 1,
    paddingBottom: spacing.lg,
  },
  header: {
    marginBottom: spacing.md,
  },
  title: {
    color: colors.text,
    fontSize: typography.sizes.xl,
    fontWeight: typography.weights.semibold,
    fontFamily: typography.family,
    lineHeight: typography.lineHeights.xl,
  },
  updated: {
    marginTop: spacing.xs,
    color: colors.textMuted,
    fontSize: typography.sizes.sm,
    fontFamily: typography.family,
    lineHeight: typography.lineHeights.sm,
  },
});
