import { JourneyProvider } from './JourneyContext';
import { UserProvider } from './UserContext';

// Wraps the app with every context the journey flow needs.
export function JourneyProviders({ children }) {
  return (
    <UserProvider>
      <JourneyProvider>{children}</JourneyProvider>
    </UserProvider>
  );
}
