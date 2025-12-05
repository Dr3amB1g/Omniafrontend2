-- OMNIA Security Fixes
-- Fixes function_search_path_mutable vulnerability
-- Run this in Supabase SQL Editor

-- ============================================
-- FIX: Set search_path on all custom functions
-- This prevents search path injection attacks
-- ============================================

-- Fix get_themes_with_access
CREATE OR REPLACE FUNCTION public.get_themes_with_access()
RETURNS TABLE (
    id UUID,
    name TEXT,
    description TEXT,
    preview_image_url TEXT,
    resource_dict_path TEXT,
    price_cents INTEGER,
    is_free BOOLEAN,
    requires_pro BOOLEAN,
    is_active BOOLEAN,
    created_at TIMESTAMPTZ,
    has_access BOOLEAN,
    is_owned BOOLEAN,
    access_reason TEXT
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    v_user_id UUID;
    v_is_pro BOOLEAN;
BEGIN
    v_user_id := auth.uid();

    SELECT subscription_tier = 'pro' INTO v_is_pro
    FROM user_profiles WHERE id = v_user_id;

    RETURN QUERY
    SELECT
        t.id,
        t.name,
        t.description,
        t.preview_image_url,
        t.resource_dict_path,
        t.price_cents,
        t.is_free,
        t.requires_pro,
        t.is_active,
        t.created_at,
        CASE
            WHEN t.is_free THEN TRUE
            WHEN v_is_pro AND t.requires_pro THEN TRUE
            WHEN EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'theme' AND ui.item_id = t.id) THEN TRUE
            ELSE FALSE
        END as has_access,
        EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'theme' AND ui.item_id = t.id) as is_owned,
        CASE
            WHEN t.is_free THEN 'free'
            WHEN EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'theme' AND ui.item_id = t.id) THEN 'purchased'
            WHEN v_is_pro AND t.requires_pro THEN 'pro_subscription'
            ELSE 'none'
        END as access_reason
    FROM themes t
    WHERE t.is_active = TRUE
    ORDER BY t.is_free DESC, t.requires_pro ASC, t.name ASC;
END;
$$;

-- Fix get_widgets_with_access
CREATE OR REPLACE FUNCTION public.get_widgets_with_access()
RETURNS TABLE (
    id UUID,
    name TEXT,
    description TEXT,
    preview_image_url TEXT,
    component_name TEXT,
    default_width INTEGER,
    default_height INTEGER,
    min_width INTEGER,
    min_height INTEGER,
    price_cents INTEGER,
    is_free BOOLEAN,
    requires_pro BOOLEAN,
    is_active BOOLEAN,
    created_at TIMESTAMPTZ,
    has_access BOOLEAN,
    is_owned BOOLEAN,
    access_reason TEXT
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    v_user_id UUID;
    v_is_pro BOOLEAN;
BEGIN
    v_user_id := auth.uid();

    SELECT subscription_tier = 'pro' INTO v_is_pro
    FROM user_profiles WHERE id = v_user_id;

    RETURN QUERY
    SELECT
        w.id,
        w.name,
        w.description,
        w.preview_image_url,
        w.component_name,
        w.default_width,
        w.default_height,
        w.min_width,
        w.min_height,
        w.price_cents,
        w.is_free,
        w.requires_pro,
        w.is_active,
        w.created_at,
        CASE
            WHEN w.is_free THEN TRUE
            WHEN v_is_pro AND w.requires_pro THEN TRUE
            WHEN EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'widget' AND ui.item_id = w.id) THEN TRUE
            ELSE FALSE
        END as has_access,
        EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'widget' AND ui.item_id = w.id) as is_owned,
        CASE
            WHEN w.is_free THEN 'free'
            WHEN EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'widget' AND ui.item_id = w.id) THEN 'purchased'
            WHEN v_is_pro AND w.requires_pro THEN 'pro_subscription'
            ELSE 'none'
        END as access_reason
    FROM widgets w
    WHERE w.is_active = TRUE
    ORDER BY w.is_free DESC, w.requires_pro ASC, w.name ASC;
END;
$$;

-- Fix set_active_theme
CREATE OR REPLACE FUNCTION public.set_active_theme(p_theme_id UUID)
RETURNS BOOLEAN
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    v_user_id UUID;
    v_has_access BOOLEAN;
BEGIN
    v_user_id := auth.uid();

    SELECT has_access INTO v_has_access
    FROM get_themes_with_access()
    WHERE id = p_theme_id;

    IF NOT v_has_access THEN
        RAISE EXCEPTION 'No access to this theme';
    END IF;

    UPDATE user_profiles
    SET active_theme_id = p_theme_id, updated_at = NOW()
    WHERE id = v_user_id;

    RETURN TRUE;
END;
$$;

-- Fix get_subscription_benefits
CREATE OR REPLACE FUNCTION public.get_subscription_benefits()
RETURNS TABLE (
    tier TEXT,
    max_dashboard_widgets INTEGER,
    can_use_pro_themes BOOLEAN,
    can_use_pro_widgets BOOLEAN,
    has_priority_support BOOLEAN,
    has_early_access BOOLEAN
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    v_tier TEXT;
BEGIN
    SELECT subscription_tier INTO v_tier
    FROM user_profiles
    WHERE id = auth.uid();

    IF v_tier = 'pro' THEN
        RETURN QUERY SELECT
            'pro'::TEXT,
            20,
            TRUE,
            TRUE,
            TRUE,
            TRUE;
    ELSE
        RETURN QUERY SELECT
            'free'::TEXT,
            6,
            FALSE,
            FALSE,
            FALSE,
            FALSE;
    END IF;
END;
$$;

-- Fix add_to_cart
CREATE OR REPLACE FUNCTION public.add_to_cart(
    p_item_type TEXT,
    p_item_id UUID
)
RETURNS UUID
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    v_user_id UUID;
    v_cart_id UUID;
    v_already_owned BOOLEAN;
    v_already_in_cart BOOLEAN;
BEGIN
    v_user_id := auth.uid();

    SELECT EXISTS (
        SELECT 1 FROM user_inventory
        WHERE user_id = v_user_id AND item_type = p_item_type AND item_id = p_item_id
    ) INTO v_already_owned;

    IF v_already_owned THEN
        RAISE EXCEPTION 'You already own this item';
    END IF;

    SELECT EXISTS (
        SELECT 1 FROM shopping_cart
        WHERE user_id = v_user_id AND item_type = p_item_type AND item_id = p_item_id
    ) INTO v_already_in_cart;

    IF v_already_in_cart THEN
        RAISE EXCEPTION 'Item already in cart';
    END IF;

    INSERT INTO shopping_cart (user_id, item_type, item_id)
    VALUES (v_user_id, p_item_type, p_item_id)
    RETURNING id INTO v_cart_id;

    RETURN v_cart_id;
END;
$$;

-- Fix remove_from_cart
CREATE OR REPLACE FUNCTION public.remove_from_cart(p_cart_id UUID)
RETURNS BOOLEAN
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
    DELETE FROM shopping_cart
    WHERE id = p_cart_id AND user_id = auth.uid();

    RETURN FOUND;
END;
$$;

-- Fix get_cart
CREATE OR REPLACE FUNCTION public.get_cart()
RETURNS TABLE (
    cart_id UUID,
    item_type TEXT,
    item_id UUID,
    item_name TEXT,
    item_description TEXT,
    preview_image_url TEXT,
    price_cents INTEGER,
    added_at TIMESTAMPTZ
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
    RETURN QUERY
    SELECT
        sc.id as cart_id,
        sc.item_type,
        sc.item_id,
        COALESCE(t.name, w.name) as item_name,
        COALESCE(t.description, w.description) as item_description,
        COALESCE(t.preview_image_url, w.preview_image_url) as preview_image_url,
        COALESCE(t.price_cents, w.price_cents) as price_cents,
        sc.added_at
    FROM shopping_cart sc
    LEFT JOIN themes t ON sc.item_type = 'theme' AND sc.item_id = t.id
    LEFT JOIN widgets w ON sc.item_type = 'widget' AND sc.item_id = w.id
    WHERE sc.user_id = auth.uid()
    ORDER BY sc.added_at DESC;
END;
$$;

-- Fix get_cart_total
CREATE OR REPLACE FUNCTION public.get_cart_total()
RETURNS INTEGER
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    v_total INTEGER;
BEGIN
    SELECT COALESCE(SUM(
        CASE
            WHEN sc.item_type = 'theme' THEN t.price_cents
            WHEN sc.item_type = 'widget' THEN w.price_cents
            ELSE 0
        END
    ), 0) INTO v_total
    FROM shopping_cart sc
    LEFT JOIN themes t ON sc.item_type = 'theme' AND sc.item_id = t.id
    LEFT JOIN widgets w ON sc.item_type = 'widget' AND sc.item_id = w.id
    WHERE sc.user_id = auth.uid();

    RETURN v_total;
END;
$$;

-- Fix clear_cart
CREATE OR REPLACE FUNCTION public.clear_cart()
RETURNS BOOLEAN
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
    DELETE FROM shopping_cart WHERE user_id = auth.uid();
    RETURN TRUE;
END;
$$;

-- Fix get_profile
CREATE OR REPLACE FUNCTION public.get_profile()
RETURNS TABLE (
    id UUID,
    display_name TEXT,
    avatar_url TEXT,
    subscription_tier TEXT,
    subscription_expires_at TIMESTAMPTZ,
    active_theme_id UUID,
    created_at TIMESTAMPTZ,
    updated_at TIMESTAMPTZ
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
    RETURN QUERY
    SELECT
        up.id,
        up.display_name,
        up.avatar_url,
        up.subscription_tier,
        up.subscription_expires_at,
        up.active_theme_id,
        up.created_at,
        up.updated_at
    FROM user_profiles up
    WHERE up.id = auth.uid();
END;
$$;

-- Fix update_profile
CREATE OR REPLACE FUNCTION public.update_profile(
    p_display_name TEXT DEFAULT NULL,
    p_avatar_url TEXT DEFAULT NULL
)
RETURNS BOOLEAN
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
    UPDATE user_profiles
    SET
        display_name = COALESCE(p_display_name, display_name),
        avatar_url = COALESCE(p_avatar_url, avatar_url),
        updated_at = NOW()
    WHERE id = auth.uid();

    RETURN FOUND;
END;
$$;

-- Fix delete_account (GDPR compliant)
CREATE OR REPLACE FUNCTION public.delete_account()
RETURNS BOOLEAN
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    v_user_id UUID;
BEGIN
    v_user_id := auth.uid();

    DELETE FROM user_dashboard_widgets WHERE user_id = v_user_id;
    DELETE FROM shopping_cart WHERE user_id = v_user_id;
    DELETE FROM order_items WHERE order_id IN (SELECT id FROM orders WHERE user_id = v_user_id);
    DELETE FROM orders WHERE user_id = v_user_id;
    DELETE FROM user_inventory WHERE user_id = v_user_id;
    DELETE FROM user_profiles WHERE id = v_user_id;

    RETURN TRUE;
END;
$$;

-- Fix process_payment_success
CREATE OR REPLACE FUNCTION public.process_payment_success(
    p_user_id UUID,
    p_order_id UUID,
    p_stripe_payment_intent_id TEXT
)
RETURNS BOOLEAN
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
    UPDATE orders
    SET
        status = 'completed',
        stripe_payment_intent_id = p_stripe_payment_intent_id,
        completed_at = NOW()
    WHERE id = p_order_id AND user_id = p_user_id;

    INSERT INTO user_inventory (user_id, item_type, item_id)
    SELECT p_user_id, oi.item_type, oi.item_id
    FROM order_items oi
    WHERE oi.order_id = p_order_id
    ON CONFLICT (user_id, item_type, item_id) DO NOTHING;

    DELETE FROM shopping_cart WHERE user_id = p_user_id;

    RETURN TRUE;
END;
$$;

-- Fix upgrade_to_pro
CREATE OR REPLACE FUNCTION public.upgrade_to_pro(
    p_user_id UUID,
    p_expires_at TIMESTAMPTZ,
    p_stripe_customer_id TEXT DEFAULT NULL
)
RETURNS BOOLEAN
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
    UPDATE user_profiles
    SET
        subscription_tier = 'pro',
        subscription_expires_at = p_expires_at,
        stripe_customer_id = COALESCE(p_stripe_customer_id, stripe_customer_id),
        updated_at = NOW()
    WHERE id = p_user_id;

    RETURN FOUND;
END;
$$;

-- Fix downgrade_to_free
CREATE OR REPLACE FUNCTION public.downgrade_to_free(p_user_id UUID)
RETURNS BOOLEAN
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
    UPDATE user_profiles
    SET
        subscription_tier = 'free',
        subscription_expires_at = NULL,
        updated_at = NOW()
    WHERE id = p_user_id;

    RETURN FOUND;
END;
$$;

-- ============================================
-- Grant execute permissions
-- ============================================
GRANT EXECUTE ON FUNCTION public.get_themes_with_access() TO authenticated;
GRANT EXECUTE ON FUNCTION public.get_widgets_with_access() TO authenticated;
GRANT EXECUTE ON FUNCTION public.set_active_theme(UUID) TO authenticated;
GRANT EXECUTE ON FUNCTION public.get_subscription_benefits() TO authenticated;
GRANT EXECUTE ON FUNCTION public.add_to_cart(TEXT, UUID) TO authenticated;
GRANT EXECUTE ON FUNCTION public.remove_from_cart(UUID) TO authenticated;
GRANT EXECUTE ON FUNCTION public.get_cart() TO authenticated;
GRANT EXECUTE ON FUNCTION public.get_cart_total() TO authenticated;
GRANT EXECUTE ON FUNCTION public.clear_cart() TO authenticated;
GRANT EXECUTE ON FUNCTION public.get_profile() TO authenticated;
GRANT EXECUTE ON FUNCTION public.update_profile(TEXT, TEXT) TO authenticated;
GRANT EXECUTE ON FUNCTION public.delete_account() TO authenticated;
GRANT EXECUTE ON FUNCTION public.process_payment_success(UUID, UUID, TEXT) TO service_role;
GRANT EXECUTE ON FUNCTION public.upgrade_to_pro(UUID, TIMESTAMPTZ, TEXT) TO service_role;
GRANT EXECUTE ON FUNCTION public.downgrade_to_free(UUID) TO service_role;
