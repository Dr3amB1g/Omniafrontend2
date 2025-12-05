# OMNIA Complete UI/UX Redesign Overhaul Plan

## Brand Identity
- **Primary**: Electric Purple (#7A3DF0)
- **Secondary**: Neon Orange (#FF7A00)
- **Accent**: Hot Pink (#E84393)
- **Goal**: AAA gaming aesthetic (Discord, Steam, NVIDIA level)

---

## Priority Order

### 1. PC ORGANIZER (HIGHEST PRIORITY)
**Current Issues:**
- Looks like random components thrown together
- Doesn't match premium gaming theme
- Cards lack visual cohesion
- Lists are plain and unpolished

**Complete Redesign:**

#### A. New Premium Hero (200px height)
- Full-width vibrant gradient (Orange → Pink → Purple)
- Large animated health score ring with pulsing glow
- Glass overlay with shimmer effect
- Quick stat pills: "X Issues Found" | "Y Drives Monitored"
- CTA buttons with neon hover effects

#### B. Unified Premium Card System
```
Style: OrganizerPremiumCard
- Background: #18181A with subtle gradient overlay
- Border: 1px #2A2A2E, on hover → neon gradient border
- Corner radius: 16px
- DropShadow: Purple glow on hover
- Scale: 1.01 on hover with smooth transition
```

#### C. Storage Section Redesign
- Premium drive cards in 3-column grid
- Circular animated progress rings (not bars)
- Drive icons with category-based colors
- Hover state reveals "Analyze" action button
- Free space shown prominently

#### D. Startup Programs Redesign
- Steam-style list with premium row cards
- Toggle switches with neon gradient when ON
- Impact badges: Green (Low), Orange (Medium), Red (High)
- OMNIA badge for own entries
- Hover reveals quick actions

#### E. Desktop Items Redesign
- Segmented category bar with animated proportions
- Category legend with counts
- File list with colored category icons
- Bulk selection with floating action bar
- Empty state with dramatic illustration

---

### 2. GAME LIBRARY
**Current Issues:**
- 14+ platform filter buttons cluttering the UI
- Filter bar overwhelming and confusing
- "Show All" toggle adds complexity

**Redesign:**

#### A. Simplified Platform Filters
- Show only: ALL | FAVORITES | UPDATES | (Separator) | Top 4 installed platforms
- "More Platforms" dropdown button for remaining 10+ platforms
- Dropdown with checkboxes for multi-select filtering
- Remove "Show All" toggle entirely

#### B. Categories Improvement
- Keep dropdown but style it to match theme
- Add visual category icons in dropdown

#### C. Game Cards Polish
- Verify hover glow works consistently
- Ensure play overlay animates smoothly
- Better empty state when no cover art

---

### 3. PERFORMANCE
**Current Issues:**
- Layout needs dramatic overhaul
- Metrics need better visual hierarchy

**Redesign:**

#### A. Hero Section (180px)
- System status summary with real-time pulse
- CPU / GPU / RAM mini gauges in hero
- "Optimize Now" CTA with glow

#### B. Metrics Dashboard (3-column grid)
- Each metric in premium glass card
- Animated circular gauge (not bar)
- Real-time value with unit
- Trend indicator (up/down arrow)

#### C. Optimization Toggles
- Grouped by category (Gaming, Power, Memory)
- Each toggle in card with icon + description
- Visual before/after indicator

---

### 4. ACCESSORIES
**Current Issues:**
- Device cards need premium treatment
- Layout doesn't feel cohesive

**Redesign:**

#### A. Hero Section (160px)
- "Connected Devices" title with count badge
- Quick actions: "Scan Devices" | "Settings"

#### B. Device Cards (2-3 column grid)
- Product image/icon prominently displayed
- Device name + type
- Connection status indicator (green dot = connected)
- "Open Software" action button
- Hover reveals additional actions

#### C. Software Section
- Collapsible groups by manufacturer
- Install/Update buttons with progress state
- Version badges

---

### 5. SETTINGS
**Current Issues:**
- Doesn't match premium app theme
- Cards lack visual impact

**Redesign:**

#### A. Vertical Navigation Tabs
- Left sidebar with category icons
- Active state: neon indicator bar + highlighted background
- Categories: General, Appearance, Notifications, Privacy, About

#### B. Setting Cards
- Each setting in styled card
- Toggle switches match brand colors
- Dropdown menus styled to theme
- Section headers with subtle dividers

#### C. Theme Section
- Visual theme previews in grid
- Live preview on hover
- Custom accent color picker

---

### 6. ACCOUNT/PROFILE (User reported NO visible changes)
**Issues:**
- ProfileSection hover effect not visible enough
- Profile panel lacks dramatic styling

**Fixes:**

#### A. ProfileSection Style Enhancement
```xaml
Current: BorderBrush hover → subtle gradient
NEW:
- Background changes to gradient overlay on hover
- Border becomes neon glow (2px, blurred)
- Scale 1.02 on hover
- DropShadow appears on hover
```

#### B. Profile Banner Enhancement
- Add animated gradient that shifts
- Floating particle effect overlay
- Avatar ring with pulsing glow

#### C. Profile Cards
- Apply same premium card style as PC Organizer
- Add hover scale and glow effects
- Better visual hierarchy

---

## Implementation Files

| File | Changes |
|------|---------|
| `PCOrganizerView.xaml` | Complete restructure - hero, cards, lists |
| `GameLibraryView.xaml` | Simplify platform filters, add dropdown |
| `PerformanceView.xaml` | New layout with metrics grid |
| `AccessoriesView.xaml` | Device cards grid redesign |
| `SettingsView.xaml` | Vertical nav + styled cards |
| `AccountView.xaml` | Enhanced ProfileSection, visible hover effects |

---

## Shared Styles to Create

1. **PremiumCard** - Base card with hover glow
2. **PremiumListItem** - Row card for lists
3. **NeonToggle** - Toggle switch with gradient
4. **AnimatedGauge** - Circular progress ring
5. **CategoryPill** - Colored badge for categories

---

## Ready to Implement

**Starting with: PC ORGANIZER** (highest priority per user request)

Proceeding with full implementation now.
