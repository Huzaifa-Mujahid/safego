import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { Text } from 'react-native';
import { colors } from '../theme/colors';
import { typography } from '../theme/typography';
import ActiveJourneyScreen from '../screens/ActiveJourneyScreen';
import DashboardScreen from '../screens/DashboardScreen';
import HistoryScreen from '../screens/HistoryScreen';
import HomeScreen from '../screens/HomeScreen';
import JourneyDetailScreen from '../screens/JourneyDetailScreen';
import LoginScreen from '../screens/LoginScreen';
import RouteResultScreen from '../screens/RouteResultScreen';
import StartJourneyScreen from '../screens/StartJourneyScreen';
import { ROUTES } from './routes';

const Stack = createNativeStackNavigator();
const Tab = createBottomTabNavigator();

// Simple text glyphs so the skeleton needs no icon library.
const TAB_ICONS = {
  [ROUTES.Home]: '\u2302',
  [ROUTES.History]: '\u25F7',
  [ROUTES.Dashboard]: '\u25A6',
};

const headerTitleStyle = {
  color: colors.primary,
  fontSize: typography.sizes.lg,
  fontWeight: typography.weights.semibold,
  fontFamily: typography.family,
};

function MainTabs() {
  return (
    <Tab.Navigator
      screenOptions={({ route }) => ({
        headerStyle: { backgroundColor: colors.background },
        headerTitleStyle,
        headerShadowVisible: false,
        tabBarActiveTintColor: colors.primary,
        tabBarInactiveTintColor: colors.textMuted,
        tabBarStyle: {
          backgroundColor: colors.background,
          borderTopColor: colors.border,
        },
        tabBarIcon: ({ color }) => (
          <Text style={{ color, fontSize: typography.sizes.lg }}>
            {TAB_ICONS[route.name] ?? '\u25CB'}
          </Text>
        ),
      })}
    >
      <Tab.Screen name={ROUTES.Home} component={HomeScreen} options={{ title: 'Home' }} />
      <Tab.Screen name={ROUTES.History} component={HistoryScreen} options={{ title: 'History' }} />
      <Tab.Screen
        name={ROUTES.Dashboard}
        component={DashboardScreen}
        options={{ title: 'Dashboard' }}
      />
    </Tab.Navigator>
  );
}

/**
 * Root navigation: Login -> tabs (Home, History, Dashboard) and stacked journey screens.
 * The design has a Contacts tab; it is not part of the current scope, so the third
 * tab is Dashboard instead (see docs/DESIGN_NOTES.md).
 */
export default function AppNavigator() {
  return (
    <Stack.Navigator
      screenOptions={{
        headerStyle: { backgroundColor: colors.background },
        headerTintColor: colors.primary,
        headerTitleStyle,
        headerShadowVisible: false,
        contentStyle: { backgroundColor: colors.background },
      }}
    >
      <Stack.Screen
        name={ROUTES.Login}
        component={LoginScreen}
        options={{ headerShown: false }}
      />
      <Stack.Screen name={ROUTES.Main} component={MainTabs} options={{ headerShown: false }} />
      <Stack.Screen
        name={ROUTES.StartJourney}
        component={StartJourneyScreen}
        options={{ title: 'New journey' }}
      />
      <Stack.Screen
        name={ROUTES.RouteResult}
        component={RouteResultScreen}
        options={{ title: 'Route' }}
      />
      <Stack.Screen
        name={ROUTES.ActiveJourney}
        component={ActiveJourneyScreen}
        options={{ title: 'Live journey' }}
      />
      <Stack.Screen
        name={ROUTES.JourneyDetail}
        component={JourneyDetailScreen}
        options={{ title: 'Journey details' }}
      />
    </Stack.Navigator>
  );
}
