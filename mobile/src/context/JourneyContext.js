import { createContext, useCallback, useContext, useMemo, useState } from 'react';

// Holds the journey the traveller is currently on.
const JourneyContext = createContext(null);

export function JourneyProvider({ children }) {
  const [activeJourney, setActiveJourneyState] = useState(null);

  const setActiveJourney = useCallback((journey) => {
    setActiveJourneyState(journey);
  }, []);

  const clearJourney = useCallback(() => {
    setActiveJourneyState(null);
  }, []);

  const value = useMemo(
    () => ({ activeJourney, setActiveJourney, clearJourney }),
    [activeJourney, setActiveJourney, clearJourney]
  );

  return <JourneyContext.Provider value={value}>{children}</JourneyContext.Provider>;
}

export function useJourney() {
  const context = useContext(JourneyContext);
  if (!context) {
    throw new Error('useJourney must be used inside JourneyProvider');
  }
  return context;
}
