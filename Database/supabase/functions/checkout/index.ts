// OMNIA Stripe Checkout Edge Function
// Creates a Stripe Checkout session for cart items or subscriptions

import { serve } from "https://deno.land/std@0.168.0/http/server.ts";
import { createClient } from "https://esm.sh/@supabase/supabase-js@2";
import Stripe from "https://esm.sh/stripe@13.6.0?target=deno";

const stripe = new Stripe(Deno.env.get("STRIPE_SECRET_KEY")!, {
  apiVersion: "2023-10-16",
});

const supabaseUrl = Deno.env.get("SUPABASE_URL")!;
const supabaseServiceKey = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!;

const corsHeaders = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Headers": "authorization, x-client-info, apikey, content-type",
};

interface CheckoutRequest {
  type: "cart" | "subscription";
  price_id?: string; // For subscription
}

serve(async (req) => {
  // Handle CORS preflight
  if (req.method === "OPTIONS") {
    return new Response("ok", { headers: corsHeaders });
  }

  try {
    // Get user from auth header
    const authHeader = req.headers.get("Authorization")!;
    const supabase = createClient(supabaseUrl, supabaseServiceKey, {
      global: { headers: { Authorization: authHeader } },
    });

    const { data: { user }, error: userError } = await supabase.auth.getUser();
    if (userError || !user) {
      return new Response(
        JSON.stringify({ error: "Unauthorized" }),
        { status: 401, headers: { ...corsHeaders, "Content-Type": "application/json" } }
      );
    }

    const { type, price_id } = await req.json() as CheckoutRequest;

    // Get or create Stripe customer
    const { data: profile } = await supabase
      .from("user_profiles")
      .select("stripe_customer_id, display_name")
      .eq("id", user.id)
      .single();

    let customerId = profile?.stripe_customer_id;

    if (!customerId) {
      const customer = await stripe.customers.create({
        email: user.email,
        name: profile?.display_name || undefined,
        metadata: { supabase_user_id: user.id },
      });
      customerId = customer.id;

      // Save customer ID
      await supabase
        .from("user_profiles")
        .update({ stripe_customer_id: customerId })
        .eq("id", user.id);
    }

    let session: Stripe.Checkout.Session;

    if (type === "subscription") {
      // Subscription checkout
      if (!price_id) {
        return new Response(
          JSON.stringify({ error: "price_id required for subscription" }),
          { status: 400, headers: { ...corsHeaders, "Content-Type": "application/json" } }
        );
      }

      session = await stripe.checkout.sessions.create({
        customer: customerId,
        mode: "subscription",
        line_items: [{ price: price_id, quantity: 1 }],
        success_url: `${Deno.env.get("APP_URL") || "omnia://"}checkout/success?session_id={CHECKOUT_SESSION_ID}`,
        cancel_url: `${Deno.env.get("APP_URL") || "omnia://"}checkout/cancel`,
        metadata: {
          user_id: user.id,
          type: "subscription",
        },
      });
    } else {
      // Cart checkout
      const { data: cartItems } = await supabase.rpc("get_cart");

      if (!cartItems || cartItems.length === 0) {
        return new Response(
          JSON.stringify({ error: "Cart is empty" }),
          { status: 400, headers: { ...corsHeaders, "Content-Type": "application/json" } }
        );
      }

      // Create order first
      const totalCents = cartItems.reduce((sum: number, item: any) => sum + item.price_cents, 0);

      const { data: order, error: orderError } = await supabase
        .from("orders")
        .insert({
          user_id: user.id,
          total_cents: totalCents,
          status: "pending",
        })
        .select()
        .single();

      if (orderError) throw orderError;

      // Insert order items
      const orderItems = cartItems.map((item: any) => ({
        order_id: order.id,
        item_type: item.item_type,
        item_id: item.item_id,
        item_name: item.item_name,
        price_cents: item.price_cents,
      }));

      await supabase.from("order_items").insert(orderItems);

      // Create Stripe line items
      const lineItems = cartItems.map((item: any) => ({
        price_data: {
          currency: "usd",
          product_data: {
            name: item.item_name,
            description: item.item_description || undefined,
            images: item.preview_image_url ? [item.preview_image_url] : undefined,
          },
          unit_amount: item.price_cents,
        },
        quantity: 1,
      }));

      session = await stripe.checkout.sessions.create({
        customer: customerId,
        mode: "payment",
        line_items: lineItems,
        success_url: `${Deno.env.get("APP_URL") || "omnia://"}checkout/success?session_id={CHECKOUT_SESSION_ID}`,
        cancel_url: `${Deno.env.get("APP_URL") || "omnia://"}checkout/cancel`,
        metadata: {
          user_id: user.id,
          order_id: order.id,
          type: "cart",
        },
      });

      // Update order with session ID
      await supabase
        .from("orders")
        .update({ stripe_checkout_session_id: session.id })
        .eq("id", order.id);
    }

    return new Response(
      JSON.stringify({ url: session.url, session_id: session.id }),
      { headers: { ...corsHeaders, "Content-Type": "application/json" } }
    );
  } catch (error) {
    console.error("Checkout error:", error);
    return new Response(
      JSON.stringify({ error: error.message }),
      { status: 500, headers: { ...corsHeaders, "Content-Type": "application/json" } }
    );
  }
});
