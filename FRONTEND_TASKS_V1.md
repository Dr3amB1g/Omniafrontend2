# OMNIA V1.0.0 - Frontend Manager Task List
## Deadline: December 15, 2024

---

## PHASE 1: SIMPLIFICATION (Dec 1-3)
**Goal:** Remove complexity, focus on core features

### HIGH PRIORITY - Remove Features

| Task | File(s) | Status |
|------|---------|--------|
| Remove Frames from Store UI | `Views/StoreView.xaml`, `ViewModels/StoreViewModel.cs` | ⬜ |
| Remove Frames tab/section entirely | `StoreView.xaml` | ⬜ |
| Remove ProfileFrame models | `Models/StoreModels.cs` (keep but don't use) | ⬜ |
| Remove Badges from Profile | `Views/AccountView.xaml` | ⬜ |
| Remove Bio field from Profile | `Views/AccountView.xaml` | ⬜ |
| Remove Status/StatusMessage | `Views/AccountView.xaml` | ⬜ |
| Remove Social Links section | `Views/AccountView.xaml` | ⬜ |
| Remove Online Status toggle | `Views/AccountView.xaml`, `SettingsView.xaml` | ⬜ |
| Remove Reviews from Store | `Views/StoreView.xaml` | ⬜ |
| Remove Bundles from Store | `Views/StoreView.xaml` | ⬜ |
| Remove Wishlist (optional) | `Views/StoreView.xaml` | ⬜ |

### Keep These Profile Fields Only:
- ✅ Display Name
- ✅ Avatar (upload/change)
- ✅ Subscription Tier display
- ✅ Account Settings (email, password)

---

## PHASE 2: CORE FUNCTIONALITY (Dec 4-8)
**Goal:** Ensure all kept features work 100%

### Authentication Flow

| Task | File(s) | Status |
|------|---------|--------|
| Test Sign Up flow | `SupabaseService.cs`, `AccountView.xaml` | ⬜ |
| Test Sign In flow | `SupabaseService.cs`, `AccountView.xaml` | ⬜ |
| Test Sign Out | `SupabaseService.cs`, `MainWindow.xaml` | ⬜ |
| Test Password Reset | `SupabaseService.cs` | ⬜ |
| Test Google OAuth | `SupabaseService.cs` | ⬜ |
| Add "Forgot Password" link if missing | `AccountView.xaml` | ⬜ |
| Show loading spinner during auth | `AccountView.xaml` | ⬜ |
| Show error messages clearly | `AccountView.xaml` | ⬜ |

### Profile Management

| Task | File(s) | Status |
|------|---------|--------|
| Simplify profile UI (name + avatar only) | `AccountView.xaml` | ⬜ |
| Test avatar upload | `SupabaseService.cs` | ⬜ |
| Test display name update | `SupabaseService.cs` | ⬜ |
| Show subscription status clearly | `AccountView.xaml` | ⬜ |
| Add "Upgrade to Pro" button | `AccountView.xaml` | ⬜ |
| Add "Manage Subscription" button | `AccountView.xaml` | ⬜ |
| Add "Delete Account" button | `AccountView.xaml` | ⬜ |
| Confirm dialog for account deletion | `AccountView.xaml` | ⬜ |

### Store - Themes

| Task | File(s) | Status |
|------|---------|--------|
| Display themes grid | `StoreView.xaml`, `StoreViewModel.cs` | ⬜ |
| Show price/FREE badge correctly | `StoreView.xaml` | ⬜ |
| Show PRO badge for pro-only themes | `StoreView.xaml` | ⬜ |
| Show OWNED badge for purchased themes | `StoreView.xaml` | ⬜ |
| "Apply" button for owned/accessible themes | `StoreViewModel.cs` | ⬜ |
| "Get" button adds to cart | `StoreViewModel.cs` | ⬜ |
| "Upgrade" button for pro-only (redirect) | `StoreViewModel.cs` | ⬜ |
| **Test theme actually applies to app** | `App.xaml.cs`, resources | ⬜ |
| Active theme indicator | `StoreView.xaml` | ⬜ |

### Store - Widgets

| Task | File(s) | Status |
|------|---------|--------|
| Display widgets grid | `StoreView.xaml` | ⬜ |
| Show price/badges correctly | `StoreView.xaml` | ⬜ |
| Add to cart functionality | `StoreViewModel.cs` | ⬜ |
| Show owned widgets | `StoreView.xaml` | ⬜ |

### Shopping Cart

| Task | File(s) | Status |
|------|---------|--------|
| Cart icon with item count | `StoreView.xaml` or `MainWindow.xaml` | ⬜ |
| Cart panel/popup showing items | `StoreView.xaml` | ⬜ |
| Remove item from cart | `StoreViewModel.cs` | ⬜ |
| Show cart total | `StoreView.xaml` | ⬜ |
| "Checkout" button | `StoreViewModel.cs` | ⬜ |
| Open Stripe Checkout (browser) | `StoreService.cs` | ⬜ |
| Handle checkout success | App deep link handling | ⬜ |
| Clear cart after successful purchase | `StoreService.cs` | ⬜ |

### Subscription Purchase

| Task | File(s) | Status |
|------|---------|--------|
| "Upgrade to Pro" triggers Stripe checkout | `AccountView.xaml`, `StoreService.cs` | ⬜ |
| Show Pro Monthly ($4.99) option | UI | ⬜ |
| Show Pro Yearly ($49.99) option | UI | ⬜ |
| Handle subscription success | Webhook → profile update | ⬜ |
| "Manage Subscription" opens Stripe portal | `StoreService.cs` | ⬜ |

---

## PHASE 3: APP TABS VERIFICATION (Dec 9-11)
**Goal:** Every tab works, no dead buttons

### Dashboard Tab

| Task | Status |
|------|--------|
| Recent games display correctly | ⬜ |
| System stats widgets work | ⬜ |
| Quick launch works | ⬜ |
| No console errors | ⬜ |

### Game Library Tab

| Task | Status |
|------|--------|
| Games load from installed platforms | ⬜ |
| Game launch works | ⬜ |
| Platform icons display | ⬜ |
| Search/filter works | ⬜ |
| Empty state if no games | ⬜ |

### Hardware Tab

| Task | Status |
|------|--------|
| CPU/GPU/RAM stats display | ⬜ |
| Temperature readings work | ⬜ |
| Graphs render correctly | ⬜ |
| Graceful handling if no hardware data | ⬜ |

### Performance Tab

| Task | Status |
|------|--------|
| FPS monitoring works (when game running) | ⬜ |
| Shows "No game running" state | ⬜ |
| Graphs display correctly | ⬜ |

### Settings Tab

| Task | Status |
|------|--------|
| Theme selection works | ⬜ |
| Notifications toggles work | ⬜ |
| Startup with Windows toggle | ⬜ |
| All toggles save correctly | ⬜ |

### PC Organizer Tab

| Task | Status |
|------|--------|
| Startup apps list loads | ⬜ |
| Enable/disable startup apps | ⬜ |
| Background processes display | ⬜ |

### Mod Assistant Tab

| Task | Status |
|------|--------|
| Detects installed mod managers | ⬜ |
| Shows installed mods | ⬜ |
| Or shows "No mods" state | ⬜ |

### Accessories Tab

| Task | Status |
|------|--------|
| Detects connected devices | ⬜ |
| Shows device info | ⬜ |
| Links to software downloads | ⬜ |

---

## PHASE 4: POLISH & BRANDING (Dec 12-13)
**Goal:** Professional, consistent look

### Branding

| Task | Status |
|------|--------|
| OMNIA logo displays everywhere needed | ⬜ |
| Consistent color scheme | ⬜ |
| Font consistency (Inter/Orbitron) | ⬜ |
| App icon is correct | ⬜ |
| Window title is "OMNIA" | ⬜ |
| About section has version 1.0.0 | ⬜ |

### Loading States

| Task | Status |
|------|--------|
| Loading spinner on auth actions | ⬜ |
| Loading spinner on store load | ⬜ |
| Loading spinner on checkout | ⬜ |
| Skeleton loaders for lists (optional) | ⬜ |

### Empty States

| Task | Status |
|------|--------|
| "No games found" in library | ⬜ |
| "Cart is empty" in store | ⬜ |
| "No notifications" message | ⬜ |
| Helpful text/actions in empty states | ⬜ |

### Error Handling

| Task | Status |
|------|--------|
| Network error messages user-friendly | ⬜ |
| Auth error messages clear | ⬜ |
| Payment error handling | ⬜ |
| Retry buttons where appropriate | ⬜ |

---

## PHASE 5: TESTING & SECURITY (Dec 14-15)
**Goal:** Bug-free, secure launch

### Full App Walkthrough

| Task | Status |
|------|--------|
| Fresh install experience | ⬜ |
| Onboarding flow works | ⬜ |
| Sign up → use app → purchase flow | ⬜ |
| All navigation works | ⬜ |
| No crashes | ⬜ |
| No console errors | ⬜ |

### Edge Cases

| Task | Status |
|------|--------|
| No internet connection handling | ⬜ |
| Expired token refresh | ⬜ |
| Invalid input handling | ⬜ |
| Rapid clicking doesn't break things | ⬜ |

### Security Checklist

| Task | Status |
|------|--------|
| No API keys in code (use appsettings.json) | ⬜ |
| Tokens stored securely | ⬜ |
| HTTPS for all requests | ⬜ |
| Input validation on forms | ⬜ |
| No sensitive data in logs | ⬜ |

### Performance

| Task | Status |
|------|--------|
| App launches in < 5 seconds | ⬜ |
| No memory leaks | ⬜ |
| UI stays responsive | ⬜ |
| Idle CPU usage < 1% | ⬜ |

---

## FILES TO MODIFY (Summary)

### High-Touch Files:
1. `Views/AccountView.xaml` - Simplify profile
2. `Views/StoreView.xaml` - Remove frames, reviews, bundles
3. `ViewModels/StoreViewModel.cs` - Cart/checkout flow
4. `Services/StoreService.cs` - Connect to Edge Functions
5. `Services/SupabaseService.cs` - Verify auth flow
6. `MainWindow.xaml` - Navigation, notifications

### May Need Updates:
- `Models/StoreModels.cs` - Remove unused models
- `Models/ProfileExtensions.cs` - Simplify
- `App.xaml` - Theme switching
- `Resources/Styles/*.xaml` - Branding consistency

---

## DAILY CHECKLIST

### Dec 1-3: Simplification
- [ ] Remove all unnecessary UI elements
- [ ] Profile shows only: avatar, name, subscription
- [ ] Store shows only: themes, widgets

### Dec 4-6: Auth & Profile
- [ ] Sign up/in/out works perfectly
- [ ] Profile edit works
- [ ] Account deletion works

### Dec 7-8: Store & Payments
- [ ] Themes display and apply
- [ ] Cart works
- [ ] Checkout opens Stripe
- [ ] Subscription purchase works

### Dec 9-11: All Tabs
- [ ] Every tab opens without error
- [ ] Every button does something
- [ ] No dead features

### Dec 12-13: Polish
- [ ] Consistent branding
- [ ] Loading states
- [ ] Error messages

### Dec 14-15: Testing
- [ ] Full walkthrough
- [ ] Bug fixes
- [ ] Security check
- [ ] **SHIP IT! 🚀**

---

## NOTES FOR FRONTEND MANAGER

1. **Don't add features** - We're simplifying, not expanding
2. **Test on clean install** - Delete app data and test fresh
3. **Coordinate with backend** - SQL must be run in Supabase first
4. **Use test Stripe** - Card 4242 4242 4242 4242
5. **Report blockers immediately** - Don't wait

**Backend Manager Contact:** All database/API questions go through the backend review system.

**Version:** 1.0.0
**Target Date:** December 15, 2024
