import { createContext, useCallback, useContext, useMemo, useState } from 'react';

// Simple in-memory user (no AsyncStorage). userId is built from the name.
const UserContext = createContext(null);

function buildUserId(name) {
  return `U-${name.toLowerCase().replace(/\s+/g, '')}`;
}

export function UserProvider({ children }) {
  const [name, setName] = useState('');
  const [userId, setUserId] = useState('');

  const login = useCallback((displayName) => {
    const trimmed = String(displayName || '').trim();
    setName(trimmed);
    setUserId(trimmed ? buildUserId(trimmed) : '');
  }, []);

  const logout = useCallback(() => {
    setName('');
    setUserId('');
  }, []);

  const value = useMemo(
    () => ({ userId, name, login, logout }),
    [userId, name, login, logout]
  );

  return <UserContext.Provider value={value}>{children}</UserContext.Provider>;
}

export function useUser() {
  const context = useContext(UserContext);
  if (!context) {
    throw new Error('useUser must be used inside UserProvider');
  }
  return context;
}
