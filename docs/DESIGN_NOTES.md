# SafeGo Design Notes

> Extracted from `/design` (13 screen images + `design.md`). This file is the
> reference for all UI implementation.

---

## 1. Screens (13 total)

| # | Image | Screen Name | Purpose |
|---|-------|-------------|---------|
| 1 | `1.png` | Sign In (Login / Register) | Email + password sign-in form |
| 2 | `2.png` | Home Hub | "Where are you going?" hero card, "Start a journey" button, recent journeys list |
| 3 | `3.png` | Trusted Contacts | Contact list with avatar initials, relation, accept/pending status |
| 4 | `4.png` | New Journey (Create Journey Configurator) | From / Destination inputs, "Share with" contact checkboxes |
| 5 | `5.png` | Live Journey Dashboard | Map panel with route line, SOS floating button, bottom sheet (ETA, sharing info, "I've arrived") |
| 6 | `6.png` | Safety Check | "Are you okay?" full-screen prompt with countdown timer, three stacked action buttons |
| 7 | `7.png` | SOS Sent (Dispatch Feedback) | Confirmation circle with checkmark, notified contacts list |
| 8 | `8.png` | Arrived (Terminal Summary) | "You've arrived" with From/To/Duration metadata card, "Done" button |
| 9 | `9.png` | Journey History | Search by place, journey list with destination, date, duration, location pin icons |
| 10 | `10.png` | Remote Contact Monitor (Live Trip) | Contact's view of traveler: map, ETA, "Last updated" timestamp, "Call Ahmed" button |
| 11 | `11.png` | Journey Arrived Safely (Live Journey variant) | Full-screen "You've arrived safely" with checkmark, sub-message, "Done" button |
| 12 | `12.png` | Journey Details | Destination title, date, duration, From/To metadata card, event timeline (Started → Deviation → Arrived) |
| 13 | `13.png` | Journey Complete | "You've arrived safely", arrival time, sharing ended notice, "Return to home" button |

---

## 2. Navigation Flow

```
Sign In ──→ Home Hub ──→ New Journey ──→ Live Journey ──→ Safety Check (modal)
                │                              │               │
                │                              ├──→ SOS Sent   │
                │                              │               └──→ I'm safe / I changed route / I need help
                │                              └──→ Arrived ──→ Journey Complete
                │
                ├──(tab)──→ Trusted Contacts
                │
                └──(tab)──→ Journey History ──→ Journey Details

Remote Contact Monitor: separate view for trusted contacts tracking a traveler.
```

### Bottom Tab Bar (3 tabs — hub screens only)
1. **Home** — Home Hub
2. **Contacts** — Trusted Contacts
3. **History** — Journey History

### Top Navigation Bar
- Left: back arrow `←`
- Center: screen name
- Right: optional context icon or empty
- Bottom border: thin Light Blue `#B9D4FF` divider line

---

## 3. Color Palette

| Token | Color | Hex | Usage |
|-------|-------|-----|-------|
| Background / Canvas | White | `#FFFFFF` | Screen backgrounds |
| Primary | Navy Blue | `#0B1F4B` | Primary text, buttons (fill), icons, active headers, route lines, SOS button, countdown, timeline |
| Container / Secondary | Light Blue | `#E6F0FF` | Cards, input field fills, secondary buttons, hero card, map panel background, avatar backgrounds |
| Border / Active State | Mid Light Blue | `#B9D4FF` | 1px structural borders, nav divider, input outlines, timeline connectors |
| Text on primary button | White | `#FFFFFF` | Button labels on Navy fill |
| Sub-label / Muted text | — | **unclear** (appears as a muted blue-grey, not explicitly defined; likely a lighter shade of Navy) | Sub-labels, descriptions, inactive tab icons |

> **Visual constraints** (from `design.md`): No gradients, no shadows heavier than
> a very soft 1px border. No badges, chips, or decorative indicators.

---

## 4. Typography

| Role | Size | Weight | Notes |
|------|------|--------|-------|
| Dashboard Big Figures (ETA "12 min", countdown "1:45") | 36–56px | SemiBold / Medium | Prominent numerals |
| Main Screen Titles ("Where are you going?", "Trusted contacts") | 28–32px | SemiBold | |
| Body & Descriptions (sub-labels, metadata) | 14px | Regular (400) | |
| Navigation & Tabs (top bar center, bottom tab labels) | 14px | Medium (500) | |

**Font family:** Geist Sans only.
**Weights used:** Regular (400), Medium (500), SemiBold (600).

---

## 5. Spacing & Layout Geometry

| Property | Value |
|----------|-------|
| Viewport target | 390 × 844 px (Android) |
| Side gutters (left/right padding) | 24px |
| Vertical spacing blocks | 16px or 24px |
| Corner radius — cards, input fields | 12px |
| Corner radius — buttons | 14px |
| Primary button height | 56px (full-width) |

---

## 6. Reusable Components

### Primary Button (Full-Width)
- Height: 56px, full-width
- Fill: Navy Blue `#0B1F4B`
- Text: White `#FFFFFF`, 14px Medium
- Corner radius: 14px
- Used in: "Sign in", "Start a journey →", "Start journey", "I've arrived", "I'm safe", "Done", "Invite by email", "Call Ahmed", "Return to home", "I'm safe now"

### Secondary Button (Light Fill)
- Fill: Light Blue `#E6F0FF`
- Text: Navy Blue `#0B1F4B`
- Corner radius: 14px
- Height: 56px
- Used in: "I changed my route"

### Outlined Button (Border Only)
- Fill: White `#FFFFFF`
- Border: 1px Navy Blue `#0B1F4B`
- Text: Navy Blue
- Corner radius: 14px
- Height: 56px
- Used in: "I need help"

### Input Field
- Fill: Light Blue `#E6F0FF`
- Corner radius: 12px
- Label above the field (14px, SemiBold, Navy)
- Text inside: 14px Regular
- Optional right icon (location pin, dropdown chevron)

### Hero Card (Home Hub)
- Fill: Light Blue `#E6F0FF`
- Corner radius: 12px
- Contains icon/illustration, descriptive text, nested primary button

### Contact Row
- Circle avatar: Light Blue `#E6F0FF` fill with Navy initial letter(s)
- Name: 14px Medium
- Relation sub-label (with person icon): 14px Regular
- Status text: "Accepted" / "Pending" right-aligned
- Chevron `>` right edge
- Bottom divider: thin Light Blue `#B9D4FF` line

### Journey List Row (Home, History)
- Location pin icon (Navy outline) on left
- Destination name: 14px Medium/SemiBold
- Date sub-label: 14px Regular
- Duration (history only): 14px Regular
- Chevron `>` right edge
- Bottom divider line

### Metadata Card (Arrived, Journey Details)
- Fill: Light Blue `#E6F0FF`
- Corner radius: 12px
- Rows: label (left) — value (right) pairs
- Left icons: location pin, destination marker, clock
- Thin internal dividers

### SOS Floating Button
- Circular, Navy Blue `#0B1F4B` fill
- White text "SOS"
- Positioned bottom-right on map panel
- Sub-label below: "Tap SOS to request help"

### Confirmation Circle (SOS Sent, Arrived Safely)
- Large circle: Navy Blue `#0B1F4B` fill
- White checkmark inside
- Centered on screen

### Event Timeline (Journey Details, History)
- Vertical Navy Blue `#0B1F4B` line (1px), left side
- Small dot nodes on the line
- Event label + time right of each dot
- Events: Started, Deviation, Arrived (with timestamps)

### Search Bar (History)
- Fill: Light Blue `#E6F0FF`
- Corner radius: 12px
- Search icon (magnifying glass) on left
- Placeholder: "Search by place"

### Bottom Navigation Bar
- Three equal-width segments
- Each segment: icon + label stacked
- Active state: Navy Blue `#0B1F4B` icon and label
- Inactive state: Muted blue-grey icon and label
- Tabs: Home (house icon), Contacts (people icon), History (clock icon)

---

## 7. Icons Used

| Icon | Where | Style |
|------|-------|-------|
| Back arrow `←` | Top nav bar (left) | Thin line, Navy Blue |
| Chevron right `>` | List rows (journey, contact) | Thin line, Navy/muted |
| Arrow right `→` | "Start a journey →" button | Inside button text |
| Location pin (circle with dot) | Home recent journeys, history list, metadata "From" | Outline, Navy Blue |
| Destination marker (pin with flag/person) | Metadata "To" row | Outline, Navy Blue |
| Navigation/send icon (paper plane) | Home hero card | Outline, Navy Blue |
| Clock icon | Metadata "Duration" row, History bottom tab | Outline, Navy Blue |
| House icon | Bottom tab "Home" | Filled (active) / outline (inactive) |
| People/contacts icon | Bottom tab "Contacts", "Sharing with" | Outline, Navy Blue |
| Clock/history icon | Bottom tab "History" | Outline, Navy Blue |
| Search / magnifying glass | History search bar | Outline, Navy Blue |
| Checkmark ✓ | SOS confirmation circle, arrived safely circle | White on Navy circle |
| Phone icon | "Call Ahmed" button | Outline, White on Navy button |
| Mail/envelope icon | "Invite by email" button | Outline, White on Navy button |
| Checkbox (filled) | Share-with contact selection | Navy Blue filled square with white check |
| Person icon (small) | Contact row relation label | Tiny outline, Navy |
| Map dot (current position) | Live journey map, remote monitor | Solid Navy dot on Light Blue canvas |

---

## 8. Notable Design Patterns

- **No gradients, no heavy shadows.** The design uses flat fills and 1px borders only.
- **Map panel** on Live Journey and Remote Monitor is abstract — Light Blue `#E6F0FF` background with Navy geometric lines and a position dot (not a real map).
- **Countdown timer** on Safety Check uses oversized Navy numerals centered.
- **Three-button stack** on Safety Check: Primary (filled) → Secondary (light fill) → Outlined.
- Loading states, error states, empty states: **unclear** (not shown in any design).
- Dashboard screen (charts): **unclear** (no design image provided for the chart/analytics dashboard).

---

## 9. Differences from ARCHITECTURE.md section 5.3 (noted in Phase 0)

- The design has a **Contacts** tab. Trusted contacts are not part of the current backend scope,
  so the bottom tabs are **Home, History, Dashboard** for now. A Contacts tab can be added later
  without changing the other screens.
- The design has **no Dashboard (charts) screen**; it is added because the Python analysis and
  `GET /api/dashboard/charts` are part of the project.
- The design does not show loading, error or empty states. These follow the same flat style
  (white background, light-blue cards, navy text, 1px borders).
