# SafeGo Mobile App UI Design System & Specification

This document provides the high-fidelity UI specifications, layout frameworks, design system rules, and comprehensive screen-by-screen blueprints for **SafeGo**, a minimal and trusted safe travel application.

---

## 1. Design System Foundations

### Typography (Geist Sans Only)
*   **Scale Structures:**
    *   **Dashboard Big Figures:** 36px to 56px (SemiBold / Medium)
    *   **Main Screen Titles:** 28px to 32px (SemiBold)
    *   **Body & Descriptions:** 14px (Regular)
    *   **Navigation & Tabs:** 14px (Medium)
*   **Weights:** Regular (400), Medium (500), SemiBold (600).

### Color Palette
*   **Background / Canvas:** White `#FFFFFF`
*   **Primary Elements:** Navy Blue `#0B1F4B` (Primary text, primary buttons, icons, active headers)
*   **Containers & Sub-actions:** Light Blue `#E6F0FF` (Cards, input fields, secondary buttons, dividers)
*   **Structural Borders & Active States:** Mid Light Blue `#B9D4FF` (1px thin crisp strokes)
*   **Visual Constraints:** No gradients, no shadows heavier than a very soft 1px border. No badges, chips, or decorative indicators.

### Layout Geometry
*   **Viewport:** Android Target Width: `390px` | Height: `844px`
*   **Gutters:** 24px consistent left/right side padding.
*   **Vertical Spacing:** 16px or 24px step blocks.
*   **Corner Radii:** 12px for content cards/input fields; 14px for primary/secondary buttons.
*   **Action Elements:** Primary full-width buttons configured to a strict `56px` height.

---

## 2. Universal Navigation Rules

### Top Navigation Bar
*   **Left Element:** Lean thin-line back arrow icon `<-` (Navy Blue)
*   **Center Element:** Screen Name (14px, Medium, Navy Blue)
*   **Right Element:** Optional context icon or empty for balancing alignment.
*   **Border:** Thin Light Blue `#B9D4FF` bottom line divider.

### Bottom Navigation Bar (Main Hub Screens Only)
*   **Layout:** Three equal width segments (Home, Contacts, History).
*   **Active State:** Icon and label colored in solid Navy Blue `#0B1F4B`.
*   **Inactive State:** Icon and label colored in Muted Blue-Grey.

---

## 3. Screen Blueprint Blueprints (10 Screens Flow)

### Screen 1: Login / Register
*   **Header:** Main Title: "Welcome to SafeGo" | Sub-label: "Sign in to continue."
*   **Input Fields:** Email, Password (12px rounded corner text containers filled with `#E6F0FF`).
*   **Primary Command:** "Sign in" (56px full-width Navy Blue fill button with `#FFFFFF` text).
*   **Footer Navigation:** Plain text link anchor: "Create an account".

### Screen 2: Home Hub
*   **Header:** Main Title: "Where are you going?"
*   **Hero Container:** Oversized Light Blue `#E6F0FF` card wrapper containing a clean nested Primary Button titled "Start a journey".
*   **Content Section:** List header "Recent journeys". 3 flat minimal rows containing text pairs only (e.g., "Downtown Market — Oct 28", "Office Block B — Oct 25").
*   **Navigation:** Active Home bottom tab bar container.

### Screen 3: Trusted Contacts
*   **Header:** Main Title: "Trusted contacts" | Sub-label: "They see your trip only after they accept."
*   **List Framework:** Vertical tabular alignment.
    *   *Row Element A:* Initial Circle Avatar (`#E6F0FF` fill with Navy initial letter) | "Sarah Jenkins" (Relation: Sister) | Status string text: "Accepted"
    *   *Row Element B:* Initial Circle Avatar | "David Miller" (Relation: Colleague) | Status string text: "Pending"
*   **Primary Command:** Bottom pinned "Invite by email" full button.
*   **Navigation:** Active Contacts bottom tab bar container.

### Screen 4: Create Journey Configurator
*   **Header:** Main Title: "New journey"
*   **Input Form Field 1:** "From" (Pre-filled state containing "Current location" text indicator).
*   **Input Form Field 2:** "Destination" (Dropdown interactive selector wrapper).
*   **Target Selection Area:** Content subtitle "Share with" pointing to a clean checkbox text matrix list matching saved trusted contacts.
*   **Primary Command:** "Start journey" button trigger.

### Screen 5: Live Journey Dashboard
*   **Top Half Map Panel:** Full-width viewport map graphics built purely from solid geometric vector lines (Navy Blue `#0B1F4B` route pathway and location anchor node dot).
*   **Float Interactive Trigger:** Bottom-Right floating map overlay containing a clean circular execution button titled "SOS" using solid Navy fill.
*   **Bottom Sheet Module:** Solid White layout drawer presenting:
    *   *Oversized Metric:* "12 min" (56px typography highlight).
    *   *Sub-labels:* "Estimated arrival 6:42 PM" and tracking info "Sharing with 2 contacts".
    *   *Primary Command:* "I've arrived" horizontal action button.

### Screen 6: Safety Check Threshold
*   **Canvas Appearance:** Clean full-screen absolute solid white surface interface.
*   **Alert Title:** Large centralized text string "Are you okay?" (36px weight).
*   **Countdown Node:** Giant numerical interface text "1:45" colored in pure Navy Blue.
*   **Description:** Clean safety notice: "Reply within 2 minutes."
*   **Command Triad (Stacked Vertical Stack):**
    1.  Top Option (Primary Filled): "I'm safe"
    2.  Middle Option (Secondary Filled): "I changed my route"
    3.  Bottom Option (Navy Border Outlined): "I need help"

### Screen 7: SOS Dispatch Feedback
*   **Header:** Main Title: "SOS sent" | Sub-label: "Your contacts have your location."
*   **Status Graphic:** Large minimal vector outline circle containing an embedded confirmation checkmark node (Navy Blue).
*   **Information Matrix:** Flat text list array naming specific emergency notified individuals (e.g., "Sarah Jenkins notified", "David Miller notified").
*   **Primary Command:** "I'm safe now" button module.

### Screen 8: Arrived Terminal Summary
*   **Header:** Main Title: "You've arrived" | Sub-label: "Sharing has stopped."
*   **Metadata Matrix:** Triple plain text row parameter component framework:
    *   Row 1: From: Johar Town Office
    *   Row 2: To: Central Residential Block
    *   Row 3: Duration: 24 minutes
*   **Primary Command:** "Done" navigation dismissal button.

### Screen 9: History Logs
*   **Header:** Main Title: "Journey history"
*   **Search Component:** Inline search input panel containing placeholder label "Search by place".
*   **Historical Timeline Tree:** Clean vertical structural axis built with 1px thin Navy Blue timeline paths connecting mini dot indicators tracking sequence intervals:
    *   *Node 1:* Started (Johar Town — 6:18 PM)
    *   *Node 2:* Deviation Detected (6:30 PM)
    *   *Node 3:* Arrived (Destination — 6:42 PM)
*   **Navigation:** Active History bottom tab bar container.

### Screen 10: Remote Contact Monitor
*   **Perspective:** Viewport representation customized for the trusted monitoring contact side app view.
*   **Header:** Main Title: "Ahmed is traveling"
*   **Live Map Container:** Shared vector tracking canvas drawing an active remote terminal position dot.
*   **Status Metrics Block:** Combined display grouping large primary text arrival estimations paired alongside a mini indicator saying "Last updated 10 sec ago".
*   **Primary Communication Command:** "Call Ahmed" quick link full action button.