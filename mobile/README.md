# Mobile

Expo (React Native, JavaScript) app for SafeGo.

This folder is owned by Aliyan (journey flow) and Aimen (history + dashboard) for screens, and by
Huzaifa for theme, navigation, `services/http.js` and `components/ui/`.

## Structure

```
mobile/
├── App.js                     # SafeAreaProvider + NavigationContainer + AppNavigator
├── index.js                   # Expo entry point
├── app.json
├── .env.example               # EXPO_PUBLIC_API_URL=http://192.168.1.5:5000
└── src/
    ├── theme/                 # colors.js, typography.js, spacing.js
    ├── components/ui/         # Button, Card, ScreenContainer, LoadingView, ErrorView, EmptyView
    ├── services/http.js       # API_URL, request(), chartUrl()
    ├── navigation/            # routes.js, AppNavigator.js
    ├── screens/               # one placeholder file per screen
    └── mocks/                 # journeyMocks, historyMocks, dashboardMocks
```

## Run

```bash
npm install
copy .env.example .env         # set your laptop LAN IP, not localhost
npx expo start                 # scan the QR code with Expo Go
```

Screens call the API only through their own API file (`journeyApi.js`, `historyApi.js`,
`dashboardApi.js`), which uses `request()` from `src/services/http.js`.
