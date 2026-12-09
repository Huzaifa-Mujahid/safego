import { NavigationContainer } from '@react-navigation/native';
import { StatusBar } from 'expo-status-bar';
import { SafeAreaProvider } from 'react-native-safe-area-context';
import AppNavigator from './src/navigation/AppNavigator';
import { JourneyProviders } from './src/context/JourneyProviders';

export default function App() {
  return (
    <SafeAreaProvider>
      <NavigationContainer>
        <StatusBar style="dark" />
        <JourneyProviders>
          <AppNavigator />
        </JourneyProviders>
      </NavigationContainer>
    </SafeAreaProvider>
  );
}
