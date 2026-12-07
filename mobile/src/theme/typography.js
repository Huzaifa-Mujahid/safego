// Typography tokens from docs/DESIGN_NOTES.md.
// Geist Sans is the design font. The app currently uses the system font because
// the Geist Sans files are not bundled yet; set `family` when the font is added.
export const typography = {
  family: undefined,
  sizes: {
    xs: 12,
    sm: 14,
    md: 16,
    lg: 20,
    xl: 28,
    xxl: 32,
    display: 36,
    huge: 56,
  },
  weights: {
    regular: '400',
    medium: '500',
    semibold: '600',
  },
  lineHeights: {
    sm: 20,
    md: 22,
    lg: 26,
    xl: 34,
    xxl: 40,
    display: 44,
    huge: 64,
  },
};
