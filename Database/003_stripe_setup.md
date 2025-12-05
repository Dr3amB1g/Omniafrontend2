# OMNIA Stripe Setup Guide

## Step 1: Create Stripe Products

Go to https://dashboard.stripe.com/products and create:

### Product 1: OMNIA Pro Monthly
- **Name:** OMNIA Pro Monthly
- **Description:** Full access to all premium themes, widgets, and features
- **Pricing:** $4.99/month (recurring)
- **Price ID:** Save this (looks like `price_xxxxx`)

### Product 2: OMNIA Pro Yearly
- **Name:** OMNIA Pro Yearly
- **Description:** Full access to all premium themes, widgets, and features. Save 17%!
- **Pricing:** $49.99/year (recurring)
- **Price ID:** Save this (looks like `price_xxxxx`)

## Step 2: Set Up Webhook

1. Go to https://dashboard.stripe.com/webhooks
2. Click "Add endpoint"
3. **Endpoint URL:** `https://rnostjdcttxfrudpdeqq.supabase.co/functions/v1/stripe-webhook`
4. **Events to listen for:**
   - `checkout.session.completed`
   - `customer.subscription.updated`
   - `customer.subscription.deleted`
   - `invoice.payment_failed`
5. Copy the **Signing secret** (starts with `whsec_`)

## Step 3: Configure Supabase Edge Functions

### Set Environment Variables

Go to Supabase Dashboard → Settings → Edge Functions → Secrets

Add these secrets:
```
STRIPE_SECRET_KEY=sk_test_xxxxx (or sk_live_xxxxx for production)
STRIPE_WEBHOOK_SECRET=whsec_xxxxx
APP_URL=omnia://
```

### Deploy Edge Functions

Using Supabase CLI:

```bash
# Install Supabase CLI if not installed
npm install -g supabase

# Login
supabase login

# Link to your project
supabase link --project-ref rnostjdcttxfrudpdeqq

# Deploy functions
supabase functions deploy checkout
supabase functions deploy stripe-webhook
supabase functions deploy customer-portal
```

Or manually via Dashboard:
1. Go to Edge Functions
2. Create new function for each (checkout, stripe-webhook, customer-portal)
3. Copy the code from the respective index.ts files

## Step 4: Update Your App

In your C# app, update the Stripe price IDs:

```csharp
// Add to a constants file or appsettings.json
public static class StripeConfig
{
    public const string ProMonthlyPriceId = "price_xxxxx"; // Your monthly price ID
    public const string ProYearlyPriceId = "price_xxxxx";  // Your yearly price ID
}
```

## Step 5: Test the Flow

1. **Test Cart Checkout:**
   - Add items to cart
   - Call checkout Edge Function
   - Complete Stripe test payment (use card 4242 4242 4242 4242)
   - Verify items appear in user_inventory

2. **Test Subscription:**
   - Start subscription checkout with price_id
   - Complete payment
   - Verify user_profiles.subscription_tier = 'pro'

3. **Test Portal:**
   - Call customer-portal Edge Function
   - Verify redirect to Stripe billing portal

## Stripe Test Cards

| Card Number | Result |
|-------------|--------|
| 4242 4242 4242 4242 | Success |
| 4000 0000 0000 0002 | Declined |
| 4000 0000 0000 9995 | Insufficient funds |

Use any future expiry date and any 3-digit CVC.

## Going Live Checklist

- [ ] Switch to live Stripe keys (sk_live_xxx)
- [ ] Update webhook endpoint to use live signing secret
- [ ] Create live products/prices (or copy from test mode)
- [ ] Test with real card (small amount, then refund)
- [ ] Enable Stripe Radar for fraud protection
