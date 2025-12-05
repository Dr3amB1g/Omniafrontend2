// OMNIA Stripe Webhook Handler
// Processes Stripe events for payments and subscriptions

import { serve } from "https://deno.land/std@0.168.0/http/server.ts";
import { createClient } from "https://esm.sh/@supabase/supabase-js@2";
import Stripe from "https://esm.sh/stripe@13.6.0?target=deno";

const stripe = new Stripe(Deno.env.get("STRIPE_SECRET_KEY")!, {
  apiVersion: "2023-10-16",
});

const webhookSecret = Deno.env.get("STRIPE_WEBHOOK_SECRET")!;
const supabaseUrl = Deno.env.get("SUPABASE_URL")!;
const supabaseServiceKey = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!;

serve(async (req) => {
  const signature = req.headers.get("stripe-signature")!;
  const body = await req.text();

  let event: Stripe.Event;

  try {
    event = stripe.webhooks.constructEvent(body, signature, webhookSecret);
  } catch (err) {
    console.error("Webhook signature verification failed:", err.message);
    return new Response(JSON.stringify({ error: "Invalid signature" }), { status: 400 });
  }

  const supabase = createClient(supabaseUrl, supabaseServiceKey);

  console.log(`Processing event: ${event.type}`);

  try {
    switch (event.type) {
      // ============================================
      // ONE-TIME PAYMENT SUCCESS
      // ============================================
      case "checkout.session.completed": {
        const session = event.data.object as Stripe.Checkout.Session;

        if (session.mode === "payment" && session.payment_status === "paid") {
          const userId = session.metadata?.user_id;
          const orderId = session.metadata?.order_id;

          if (userId && orderId) {
            // Grant items to user
            await supabase.rpc("process_payment_success", {
              p_user_id: userId,
              p_order_id: orderId,
              p_stripe_payment_intent_id: session.payment_intent as string,
            });
            console.log(`Payment processed for user ${userId}, order ${orderId}`);
          }
        }

        // Handle subscription checkout
        if (session.mode === "subscription") {
          const userId = session.metadata?.user_id;
          const subscriptionId = session.subscription as string;

          if (userId && subscriptionId) {
            const subscription = await stripe.subscriptions.retrieve(subscriptionId);
            const expiresAt = new Date(subscription.current_period_end * 1000).toISOString();

            await supabase.rpc("upgrade_to_pro", {
              p_user_id: userId,
              p_expires_at: expiresAt,
              p_stripe_customer_id: session.customer as string,
            });
            console.log(`Subscription activated for user ${userId}`);
          }
        }
        break;
      }

      // ============================================
      // SUBSCRIPTION UPDATED (renewal, plan change)
      // ============================================
      case "customer.subscription.updated": {
        const subscription = event.data.object as Stripe.Subscription;
        const customerId = subscription.customer as string;

        // Find user by Stripe customer ID
        const { data: profile } = await supabase
          .from("user_profiles")
          .select("id")
          .eq("stripe_customer_id", customerId)
          .single();

        if (profile) {
          if (subscription.status === "active") {
            const expiresAt = new Date(subscription.current_period_end * 1000).toISOString();
            await supabase.rpc("upgrade_to_pro", {
              p_user_id: profile.id,
              p_expires_at: expiresAt,
            });
            console.log(`Subscription renewed for user ${profile.id}`);
          } else if (subscription.status === "canceled" || subscription.status === "unpaid") {
            await supabase.rpc("downgrade_to_free", { p_user_id: profile.id });
            console.log(`Subscription canceled for user ${profile.id}`);
          }
        }
        break;
      }

      // ============================================
      // SUBSCRIPTION DELETED
      // ============================================
      case "customer.subscription.deleted": {
        const subscription = event.data.object as Stripe.Subscription;
        const customerId = subscription.customer as string;

        const { data: profile } = await supabase
          .from("user_profiles")
          .select("id")
          .eq("stripe_customer_id", customerId)
          .single();

        if (profile) {
          await supabase.rpc("downgrade_to_free", { p_user_id: profile.id });
          console.log(`Subscription deleted for user ${profile.id}`);
        }
        break;
      }

      // ============================================
      // PAYMENT FAILED
      // ============================================
      case "invoice.payment_failed": {
        const invoice = event.data.object as Stripe.Invoice;
        const customerId = invoice.customer as string;

        const { data: profile } = await supabase
          .from("user_profiles")
          .select("id")
          .eq("stripe_customer_id", customerId)
          .single();

        if (profile) {
          // Optionally notify user or downgrade after grace period
          console.log(`Payment failed for user ${profile.id}`);
        }
        break;
      }

      default:
        console.log(`Unhandled event type: ${event.type}`);
    }

    return new Response(JSON.stringify({ received: true }), { status: 200 });
  } catch (error) {
    console.error("Webhook processing error:", error);
    return new Response(JSON.stringify({ error: error.message }), { status: 500 });
  }
});
