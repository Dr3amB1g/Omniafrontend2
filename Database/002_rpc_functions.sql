-- ============================================
-- OMNIA V1.0.0 - RPC Functions
-- Run this AFTER 001_initial_schema.sql
-- ============================================

-- ============================================
-- GET THEMES WITH ACCESS INFO
-- Returns all themes with user's ownership/access status
-- ============================================
CREATE OR REPLACE FUNCTION get_themes_with_access()
RETURNS TABLE (
  id UUID,
  name TEXT,
  description TEXT,
  preview_image_url TEXT,
  theme_data JSONB,
  price_cents INTEGER,
  requires_subscription TEXT,
  is_default BOOLEAN,
  sort_order INTEGER,
  can_access BOOLEAN,
  access_reason TEXT,
  is_owned BOOLEAN,
  is_active_theme BOOLEAN
) AS $$
DECLARE
  v_user_id UUID := auth.uid();
  v_user_tier TEXT := 'free';
BEGIN
  -- Get user's subscription tier
  IF v_user_id IS NOT NULL THEN
    SELECT COALESCE(up.subscription_tier, 'free') INTO v_user_tier
    FROM user_profiles up WHERE up.id = v_user_id;
  END IF;

  RETURN QUERY
  SELECT
    t.id,
    t.name,
    t.description,
    t.preview_image_url,
    t.theme_data,
    t.price_cents,
    t.requires_subscription,
    t.is_default,
    t.sort_order,
    -- can_access: true if free, owned, or subscription covers it
    CASE
      WHEN t.price_cents = 0 AND t.requires_subscription IS NULL THEN TRUE
      WHEN EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'theme' AND ui.item_id = t.id) THEN TRUE
      WHEN t.requires_subscription IS NOT NULL AND v_user_tier = t.requires_subscription THEN TRUE
      WHEN t.requires_subscription IS NOT NULL AND v_user_tier = 'pro' THEN TRUE
      ELSE FALSE
    END AS can_access,
    -- access_reason
    CASE
      WHEN t.price_cents = 0 AND t.requires_subscription IS NULL THEN 'free'
      WHEN EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'theme' AND ui.item_id = t.id) THEN 'owned'
      WHEN t.requires_subscription IS NOT NULL AND (v_user_tier = t.requires_subscription OR v_user_tier = 'pro') THEN 'subscription'
      WHEN t.requires_subscription IS NOT NULL THEN 'requires_' || t.requires_subscription
      ELSE 'purchase_required'
    END AS access_reason,
    -- is_owned
    EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'theme' AND ui.item_id = t.id) AS is_owned,
    -- is_active_theme
    COALESCE((SELECT up.active_theme_id = t.id FROM user_profiles up WHERE up.id = v_user_id), t.is_default) AS is_active_theme
  FROM themes t
  WHERE t.is_active = TRUE
  ORDER BY t.sort_order, t.name;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- ============================================
-- GET WIDGETS WITH ACCESS INFO
-- ============================================
CREATE OR REPLACE FUNCTION get_widgets_with_access()
RETURNS TABLE (
  id UUID,
  name TEXT,
  description TEXT,
  widget_type TEXT,
  category TEXT,
  preview_image_url TEXT,
  price_cents INTEGER,
  requires_subscription TEXT,
  default_width INTEGER,
  default_height INTEGER,
  min_width INTEGER,
  min_height INTEGER,
  max_width INTEGER,
  max_height INTEGER,
  sort_order INTEGER,
  can_access BOOLEAN,
  access_reason TEXT,
  is_owned BOOLEAN
) AS $$
DECLARE
  v_user_id UUID := auth.uid();
  v_user_tier TEXT := 'free';
BEGIN
  IF v_user_id IS NOT NULL THEN
    SELECT COALESCE(up.subscription_tier, 'free') INTO v_user_tier
    FROM user_profiles up WHERE up.id = v_user_id;
  END IF;

  RETURN QUERY
  SELECT
    w.id,
    w.name,
    w.description,
    w.widget_type,
    w.category,
    w.preview_image_url,
    w.price_cents,
    w.requires_subscription,
    w.default_width,
    w.default_height,
    w.min_width,
    w.min_height,
    w.max_width,
    w.max_height,
    w.sort_order,
    CASE
      WHEN w.price_cents = 0 AND w.requires_subscription IS NULL THEN TRUE
      WHEN EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'widget' AND ui.item_id = w.id) THEN TRUE
      WHEN w.requires_subscription IS NOT NULL AND v_user_tier = w.requires_subscription THEN TRUE
      WHEN w.requires_subscription IS NOT NULL AND v_user_tier = 'pro' THEN TRUE
      ELSE FALSE
    END AS can_access,
    CASE
      WHEN w.price_cents = 0 AND w.requires_subscription IS NULL THEN 'free'
      WHEN EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'widget' AND ui.item_id = w.id) THEN 'owned'
      WHEN w.requires_subscription IS NOT NULL AND (v_user_tier = w.requires_subscription OR v_user_tier = 'pro') THEN 'subscription'
      WHEN w.requires_subscription IS NOT NULL THEN 'requires_' || w.requires_subscription
      ELSE 'purchase_required'
    END AS access_reason,
    EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'widget' AND ui.item_id = w.id) AS is_owned
  FROM widgets w
  WHERE w.is_active = TRUE
  ORDER BY w.sort_order, w.name;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- ============================================
-- SET ACTIVE THEME
-- ============================================
CREATE OR REPLACE FUNCTION set_active_theme(p_theme_id UUID)
RETURNS JSONB AS $$
DECLARE
  v_user_id UUID := auth.uid();
  v_can_access BOOLEAN;
BEGIN
  IF v_user_id IS NULL THEN
    RETURN jsonb_build_object('success', false, 'error', 'Not authenticated');
  END IF;

  -- Check if user can access this theme
  SELECT can_access INTO v_can_access
  FROM get_themes_with_access()
  WHERE id = p_theme_id;

  IF NOT v_can_access THEN
    RETURN jsonb_build_object('success', false, 'error', 'You do not have access to this theme');
  END IF;

  -- Update user's active theme
  UPDATE user_profiles
  SET active_theme_id = p_theme_id, updated_at = NOW()
  WHERE id = v_user_id;

  RETURN jsonb_build_object('success', true);
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- ============================================
-- GET SUBSCRIPTION BENEFITS
-- ============================================
CREATE OR REPLACE FUNCTION get_subscription_benefits()
RETURNS JSONB AS $$
DECLARE
  v_user_id UUID := auth.uid();
  v_tier TEXT := 'free';
  v_expires_at TIMESTAMPTZ;
  v_features TEXT[];
BEGIN
  IF v_user_id IS NOT NULL THEN
    SELECT
      COALESCE(subscription_tier, 'free'),
      subscription_expires_at
    INTO v_tier, v_expires_at
    FROM user_profiles
    WHERE id = v_user_id;
  END IF;

  -- Define features per tier
  IF v_tier = 'pro' THEN
    v_features := ARRAY[
      'All premium themes',
      'All premium widgets',
      'Priority support',
      'Early access to new features',
      'Cloud sync settings',
      'Custom widget layouts'
    ];
  ELSE
    v_features := ARRAY[
      'Basic themes',
      'Basic widgets',
      'Community support'
    ];
  END IF;

  RETURN jsonb_build_object(
    'user_tier', v_tier,
    'tier_display_name', CASE v_tier WHEN 'pro' THEN 'Pro' ELSE 'Free' END,
    'expires_at', v_expires_at,
    'features', v_features,
    'is_active', CASE
      WHEN v_tier = 'free' THEN TRUE
      WHEN v_expires_at IS NULL THEN TRUE
      WHEN v_expires_at > NOW() THEN TRUE
      ELSE FALSE
    END
  );
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- ============================================
-- CART FUNCTIONS
-- ============================================

-- Add to cart
CREATE OR REPLACE FUNCTION add_to_cart(
  p_item_type TEXT,
  p_item_id UUID
)
RETURNS JSONB AS $$
DECLARE
  v_user_id UUID := auth.uid();
  v_price INTEGER;
BEGIN
  IF v_user_id IS NULL THEN
    RETURN jsonb_build_object('success', false, 'error', 'Not authenticated');
  END IF;

  -- Get item price
  IF p_item_type = 'theme' THEN
    SELECT price_cents INTO v_price FROM themes WHERE id = p_item_id;
  ELSIF p_item_type = 'widget' THEN
    SELECT price_cents INTO v_price FROM widgets WHERE id = p_item_id;
  ELSE
    RETURN jsonb_build_object('success', false, 'error', 'Invalid item type');
  END IF;

  IF v_price IS NULL THEN
    RETURN jsonb_build_object('success', false, 'error', 'Item not found');
  END IF;

  -- Check if already owned
  IF EXISTS (SELECT 1 FROM user_inventory WHERE user_id = v_user_id AND item_type = p_item_type AND item_id = p_item_id) THEN
    RETURN jsonb_build_object('success', false, 'error', 'You already own this item');
  END IF;

  -- Add to cart (upsert)
  INSERT INTO shopping_cart (user_id, item_type, item_id, price_at_add)
  VALUES (v_user_id, p_item_type, p_item_id, v_price)
  ON CONFLICT (user_id, item_type, item_id) DO NOTHING;

  RETURN jsonb_build_object('success', true);
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- Remove from cart
CREATE OR REPLACE FUNCTION remove_from_cart(
  p_item_type TEXT,
  p_item_id UUID
)
RETURNS JSONB AS $$
DECLARE
  v_user_id UUID := auth.uid();
BEGIN
  IF v_user_id IS NULL THEN
    RETURN jsonb_build_object('success', false, 'error', 'Not authenticated');
  END IF;

  DELETE FROM shopping_cart
  WHERE user_id = v_user_id AND item_type = p_item_type AND item_id = p_item_id;

  RETURN jsonb_build_object('success', true);
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- Get cart
CREATE OR REPLACE FUNCTION get_cart()
RETURNS TABLE (
  id UUID,
  item_type TEXT,
  item_id UUID,
  item_name TEXT,
  item_description TEXT,
  preview_image_url TEXT,
  price_cents INTEGER,
  added_at TIMESTAMPTZ
) AS $$
DECLARE
  v_user_id UUID := auth.uid();
BEGIN
  RETURN QUERY
  SELECT
    sc.id,
    sc.item_type,
    sc.item_id,
    COALESCE(t.name, w.name) AS item_name,
    COALESCE(t.description, w.description) AS item_description,
    COALESCE(t.preview_image_url, w.preview_image_url) AS preview_image_url,
    sc.price_at_add AS price_cents,
    sc.added_at
  FROM shopping_cart sc
  LEFT JOIN themes t ON sc.item_type = 'theme' AND sc.item_id = t.id
  LEFT JOIN widgets w ON sc.item_type = 'widget' AND sc.item_id = w.id
  WHERE sc.user_id = v_user_id
  ORDER BY sc.added_at DESC;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- Get cart total
CREATE OR REPLACE FUNCTION get_cart_total()
RETURNS JSONB AS $$
DECLARE
  v_user_id UUID := auth.uid();
  v_total INTEGER;
  v_count INTEGER;
BEGIN
  SELECT COALESCE(SUM(price_at_add), 0), COUNT(*)
  INTO v_total, v_count
  FROM shopping_cart
  WHERE user_id = v_user_id;

  RETURN jsonb_build_object(
    'total_cents', v_total,
    'item_count', v_count,
    'total_display', '$' || (v_total / 100.0)::TEXT
  );
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- Clear cart
CREATE OR REPLACE FUNCTION clear_cart()
RETURNS JSONB AS $$
DECLARE
  v_user_id UUID := auth.uid();
BEGIN
  DELETE FROM shopping_cart WHERE user_id = v_user_id;
  RETURN jsonb_build_object('success', true);
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- ============================================
-- PROFILE FUNCTIONS
-- ============================================

-- Get user profile
CREATE OR REPLACE FUNCTION get_profile()
RETURNS JSONB AS $$
DECLARE
  v_user_id UUID := auth.uid();
  v_profile JSONB;
BEGIN
  IF v_user_id IS NULL THEN
    RETURN NULL;
  END IF;

  SELECT jsonb_build_object(
    'id', up.id,
    'display_name', up.display_name,
    'avatar_url', up.avatar_url,
    'subscription_tier', COALESCE(up.subscription_tier, 'free'),
    'subscription_expires_at', up.subscription_expires_at,
    'active_theme_id', up.active_theme_id,
    'created_at', up.created_at
  ) INTO v_profile
  FROM user_profiles up
  WHERE up.id = v_user_id;

  RETURN v_profile;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- Update profile
CREATE OR REPLACE FUNCTION update_profile(
  p_display_name TEXT DEFAULT NULL,
  p_avatar_url TEXT DEFAULT NULL
)
RETURNS JSONB AS $$
DECLARE
  v_user_id UUID := auth.uid();
BEGIN
  IF v_user_id IS NULL THEN
    RETURN jsonb_build_object('success', false, 'error', 'Not authenticated');
  END IF;

  UPDATE user_profiles
  SET
    display_name = COALESCE(p_display_name, display_name),
    avatar_url = COALESCE(p_avatar_url, avatar_url),
    updated_at = NOW()
  WHERE id = v_user_id;

  RETURN jsonb_build_object('success', true);
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- ============================================
-- DELETE ACCOUNT (GDPR Compliant)
-- ============================================
CREATE OR REPLACE FUNCTION delete_account()
RETURNS JSONB AS $$
DECLARE
  v_user_id UUID := auth.uid();
BEGIN
  IF v_user_id IS NULL THEN
    RETURN jsonb_build_object('success', false, 'error', 'Not authenticated');
  END IF;

  -- Delete all user data (cascades handle most)
  DELETE FROM user_dashboard_widgets WHERE user_id = v_user_id;
  DELETE FROM shopping_cart WHERE user_id = v_user_id;
  DELETE FROM user_inventory WHERE user_id = v_user_id;
  DELETE FROM user_profiles WHERE id = v_user_id;

  -- Note: The actual auth.users deletion should be done via Supabase Admin API
  -- or Edge Function with service_role key for full GDPR compliance

  RETURN jsonb_build_object(
    'success', true,
    'message', 'Account data deleted. Please sign out to complete deletion.'
  );
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- ============================================
-- PROCESS SUCCESSFUL PAYMENT
-- Called by Stripe webhook to grant items
-- ============================================
CREATE OR REPLACE FUNCTION process_payment_success(
  p_user_id UUID,
  p_order_id UUID,
  p_stripe_payment_intent_id TEXT
)
RETURNS JSONB AS $$
BEGIN
  -- Update order status
  UPDATE orders
  SET
    status = 'completed',
    stripe_payment_intent_id = p_stripe_payment_intent_id,
    completed_at = NOW()
  WHERE id = p_order_id AND user_id = p_user_id;

  -- Add items to user inventory
  INSERT INTO user_inventory (user_id, item_type, item_id)
  SELECT p_user_id, oi.item_type, oi.item_id
  FROM order_items oi
  WHERE oi.order_id = p_order_id AND oi.item_type IN ('theme', 'widget')
  ON CONFLICT (user_id, item_type, item_id) DO NOTHING;

  -- Clear cart
  DELETE FROM shopping_cart WHERE user_id = p_user_id;

  RETURN jsonb_build_object('success', true);
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- ============================================
-- UPGRADE TO PRO
-- Called by Stripe subscription webhook
-- ============================================
CREATE OR REPLACE FUNCTION upgrade_to_pro(
  p_user_id UUID,
  p_expires_at TIMESTAMPTZ,
  p_stripe_customer_id TEXT DEFAULT NULL
)
RETURNS JSONB AS $$
BEGIN
  UPDATE user_profiles
  SET
    subscription_tier = 'pro',
    subscription_expires_at = p_expires_at,
    stripe_customer_id = COALESCE(p_stripe_customer_id, stripe_customer_id),
    updated_at = NOW()
  WHERE id = p_user_id;

  RETURN jsonb_build_object('success', true);
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- ============================================
-- DOWNGRADE TO FREE
-- Called when subscription expires/cancels
-- ============================================
CREATE OR REPLACE FUNCTION downgrade_to_free(p_user_id UUID)
RETURNS JSONB AS $$
BEGIN
  UPDATE user_profiles
  SET
    subscription_tier = 'free',
    subscription_expires_at = NULL,
    updated_at = NOW()
  WHERE id = p_user_id;

  RETURN jsonb_build_object('success', true);
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- ============================================
-- GRANT PUBLIC EXECUTE ON SAFE FUNCTIONS
-- ============================================
GRANT EXECUTE ON FUNCTION get_themes_with_access() TO authenticated;
GRANT EXECUTE ON FUNCTION get_widgets_with_access() TO authenticated;
GRANT EXECUTE ON FUNCTION set_active_theme(UUID) TO authenticated;
GRANT EXECUTE ON FUNCTION get_subscription_benefits() TO authenticated;
GRANT EXECUTE ON FUNCTION add_to_cart(TEXT, UUID) TO authenticated;
GRANT EXECUTE ON FUNCTION remove_from_cart(TEXT, UUID) TO authenticated;
GRANT EXECUTE ON FUNCTION get_cart() TO authenticated;
GRANT EXECUTE ON FUNCTION get_cart_total() TO authenticated;
GRANT EXECUTE ON FUNCTION clear_cart() TO authenticated;
GRANT EXECUTE ON FUNCTION get_profile() TO authenticated;
GRANT EXECUTE ON FUNCTION update_profile(TEXT, TEXT) TO authenticated;
GRANT EXECUTE ON FUNCTION delete_account() TO authenticated;

-- Service role only (for webhooks)
GRANT EXECUTE ON FUNCTION process_payment_success(UUID, UUID, TEXT) TO service_role;
GRANT EXECUTE ON FUNCTION upgrade_to_pro(UUID, TIMESTAMPTZ, TEXT) TO service_role;
GRANT EXECUTE ON FUNCTION downgrade_to_free(UUID) TO service_role;
