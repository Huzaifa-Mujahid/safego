// SafeGo color tokens - taken from docs/DESIGN_NOTES.md.
// Always use these values; never hard-code a color in a screen or component.
export const colors = {
  background: '#FFFFFF',
  surface: '#E6F0FF',
  border: '#B9D4FF',
  primary: '#0B1F4B',
  text: '#0B1F4B',
  textOnPrimary: '#FFFFFF',
  textMuted: '#5B6B8C', // muted blue-grey for sub-labels (not defined in the design)
  success: '#1F7A4D',
  danger: '#B3261E',
  warning: '#A86200',
  overlay: 'rgba(11, 31, 75, 0.55)',
};

// Colors for journey status badges (ACTIVE / SOS / COMPLETED / CANCELLED).
export const statusColors = {
  ACTIVE: colors.success,
  SOS: colors.danger,
  COMPLETED: colors.textMuted,
  CANCELLED: colors.textMuted,
};
