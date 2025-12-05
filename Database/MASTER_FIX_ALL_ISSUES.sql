-- ============================================
-- OMNIA MASTER FIX - Security & Performance
-- Run this ONCE in Supabase SQL Editor
-- Fixes: RLS performance (auth.uid() -> SELECT auth.uid())
-- ============================================

-- ============================================
-- PART 1: FIX ALL RLS POLICIES
-- Changes auth.uid() to (SELECT auth.uid()) for performance
-- Consolidates multiple policies into single FOR ALL where possible
-- ============================================

-- account_activity
DROP POLICY IF EXISTS "Users can view own activity" ON account_activity;
CREATE POLICY "Users can view own activity" ON account_activity
  FOR SELECT USING (user_id = (SELECT auth.uid()));

-- account_deletion_requests
DROP POLICY IF EXISTS "Users can view own deletion requests" ON account_deletion_requests;
DROP POLICY IF EXISTS "Users can manage own deletion requests" ON account_deletion_requests;
DROP POLICY IF EXISTS "Users can cancel own pending deletion requests" ON account_deletion_requests;
CREATE POLICY "Users can manage own deletion requests" ON account_deletion_requests
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- active_sessions
DROP POLICY IF EXISTS "Users can manage own sessions" ON active_sessions;
CREATE POLICY "Users can manage own sessions" ON active_sessions
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- analytics_events
DROP POLICY IF EXISTS "Users can view own analytics" ON analytics_events;
DROP POLICY IF EXISTS "Users can insert own analytics" ON analytics_events;
CREATE POLICY "Users can manage own analytics" ON analytics_events
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- audit_log
DROP POLICY IF EXISTS "Users can view own audit log" ON audit_log;
CREATE POLICY "Users can view own audit log" ON audit_log
  FOR SELECT USING (user_id = (SELECT auth.uid()));

-- community_benchmarks
DROP POLICY IF EXISTS "Authenticated users can submit benchmarks" ON community_benchmarks;
CREATE POLICY "Authenticated users can submit benchmarks" ON community_benchmarks
  FOR INSERT WITH CHECK (user_id = (SELECT auth.uid()));

-- data_export_requests
DROP POLICY IF EXISTS "Users can manage own data exports" ON data_export_requests;
DROP POLICY IF EXISTS "Users can view own export requests" ON data_export_requests;
CREATE POLICY "Users can manage own data exports" ON data_export_requests
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- email_change_requests
DROP POLICY IF EXISTS "Users can manage own email changes" ON email_change_requests;
CREATE POLICY "Users can manage own email changes" ON email_change_requests
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- funnel_events
DROP POLICY IF EXISTS "Users can insert own funnel events" ON funnel_events;
CREATE POLICY "Users can insert own funnel events" ON funnel_events
  FOR INSERT WITH CHECK (user_id = (SELECT auth.uid()));

-- invoices
DROP POLICY IF EXISTS "Users can view own invoices" ON invoices;
CREATE POLICY "Users can view own invoices" ON invoices
  FOR SELECT USING (user_id = (SELECT auth.uid()));

-- login_history
DROP POLICY IF EXISTS "Users can view own login history" ON login_history;
CREATE POLICY "Users can view own login history" ON login_history
  FOR SELECT USING (user_id = (SELECT auth.uid()));

-- notification_preferences
DROP POLICY IF EXISTS "Users can manage own notification preferences" ON notification_preferences;
CREATE POLICY "Users can manage own notification preferences" ON notification_preferences
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- notifications
DROP POLICY IF EXISTS "Users can delete own notifications" ON notifications;
DROP POLICY IF EXISTS "Users can update own notifications" ON notifications;
DROP POLICY IF EXISTS "Users can view own notifications" ON notifications;
CREATE POLICY "Users can manage own notifications" ON notifications
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- payment_methods
DROP POLICY IF EXISTS "Users can view own payment methods" ON payment_methods;
CREATE POLICY "Users can view own payment methods" ON payment_methods
  FOR SELECT USING (user_id = (SELECT auth.uid()));

-- product_reviews
DROP POLICY IF EXISTS "Users can update own reviews" ON product_reviews;
DROP POLICY IF EXISTS "Users can create own reviews" ON product_reviews;
DROP POLICY IF EXISTS "Users can delete own reviews" ON product_reviews;
DROP POLICY IF EXISTS "Anyone can view reviews" ON product_reviews;
CREATE POLICY "Anyone can view reviews" ON product_reviews FOR SELECT USING (true);
CREATE POLICY "Users can manage own reviews" ON product_reviews
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- profiles
DROP POLICY IF EXISTS "Users can insert own profile" ON profiles;
DROP POLICY IF EXISTS "Users can view own profile" ON profiles;
DROP POLICY IF EXISTS "Users can update own non-subscription profile fields" ON profiles;
CREATE POLICY "Users can view own profile" ON profiles
  FOR SELECT USING (id = (SELECT auth.uid()));
CREATE POLICY "Users can update own profile" ON profiles
  FOR UPDATE USING (id = (SELECT auth.uid()));
CREATE POLICY "Users can insert own profile" ON profiles
  FOR INSERT WITH CHECK (id = (SELECT auth.uid()));

-- purchases
DROP POLICY IF EXISTS "Users can view own purchases" ON purchases;
CREATE POLICY "Users can view own purchases" ON purchases
  FOR SELECT USING (user_id = (SELECT auth.uid()));

-- push_subscriptions
DROP POLICY IF EXISTS "Users can manage own push subscriptions" ON push_subscriptions;
CREATE POLICY "Users can manage own push subscriptions" ON push_subscriptions
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- recently_viewed
DROP POLICY IF EXISTS "Users can add to own history" ON recently_viewed;
DROP POLICY IF EXISTS "Users can delete own history" ON recently_viewed;
DROP POLICY IF EXISTS "Users can update own history" ON recently_viewed;
DROP POLICY IF EXISTS "Users can view own history" ON recently_viewed;
CREATE POLICY "Users can manage own history" ON recently_viewed
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- referral_codes
DROP POLICY IF EXISTS "Users can manage own referral codes" ON referral_codes;
DROP POLICY IF EXISTS "Anyone can view active codes" ON referral_codes;
CREATE POLICY "Anyone can view active codes" ON referral_codes FOR SELECT USING (true);
CREATE POLICY "Users can manage own referral codes" ON referral_codes
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- referrals
DROP POLICY IF EXISTS "Users can view referrals they made" ON referrals;
CREATE POLICY "Users can view referrals they made" ON referrals
  FOR SELECT USING (referrer_id = (SELECT auth.uid()));

-- review_votes
DROP POLICY IF EXISTS "Users can vote" ON review_votes;
DROP POLICY IF EXISTS "Users can change their vote" ON review_votes;
DROP POLICY IF EXISTS "Users can remove their vote" ON review_votes;
DROP POLICY IF EXISTS "Anyone can view votes" ON review_votes;
CREATE POLICY "Anyone can view votes" ON review_votes FOR SELECT USING (true);
CREATE POLICY "Users can manage own votes" ON review_votes
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- shopping_cart
DROP POLICY IF EXISTS "Users can delete from own cart" ON shopping_cart;
DROP POLICY IF EXISTS "Users can view own cart" ON shopping_cart;
DROP POLICY IF EXISTS "Users can add to own cart" ON shopping_cart;
DROP POLICY IF EXISTS "Users can update own cart" ON shopping_cart;
CREATE POLICY "Users can manage own cart" ON shopping_cart
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- stripe_customers (uses id, not user_id)
DROP POLICY IF EXISTS "Users can view own stripe customer" ON stripe_customers;
CREATE POLICY "Users can view own stripe customer" ON stripe_customers
  FOR SELECT USING (id = (SELECT auth.uid()));

-- subscriptions
DROP POLICY IF EXISTS "Users can view own subscriptions" ON subscriptions;
CREATE POLICY "Users can view own subscriptions" ON subscriptions
  FOR SELECT USING (user_id = (SELECT auth.uid()));

-- user_2fa
DROP POLICY IF EXISTS "Users can manage own 2fa" ON user_2fa;
CREATE POLICY "Users can manage own 2fa" ON user_2fa
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_accessibility
DROP POLICY IF EXISTS "Users can manage own accessibility" ON user_accessibility;
CREATE POLICY "Users can manage own accessibility" ON user_accessibility
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_badges
DROP POLICY IF EXISTS "Displayed badges viewable" ON user_badges;
DROP POLICY IF EXISTS "Users can update own badge display" ON user_badges;
CREATE POLICY "Users can manage own badges" ON user_badges
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_beta_access
DROP POLICY IF EXISTS "Users can manage own beta access" ON user_beta_access;
CREATE POLICY "Users can manage own beta access" ON user_beta_access
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_bundles
DROP POLICY IF EXISTS "Users can purchase bundles" ON user_bundles;
DROP POLICY IF EXISTS "Users can view own bundles" ON user_bundles;
CREATE POLICY "Users can manage own bundles" ON user_bundles
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_consents
DROP POLICY IF EXISTS "Users can view own consents" ON user_consents;
DROP POLICY IF EXISTS "Users can add consents" ON user_consents;
CREATE POLICY "Users can manage own consents" ON user_consents
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_dashboard_widgets
DROP POLICY IF EXISTS "Users can manage own dashboard widgets" ON user_dashboard_widgets;
CREATE POLICY "Users can manage own dashboard widgets" ON user_dashboard_widgets
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_detected_devices
DROP POLICY IF EXISTS "Users can manage their detected devices" ON user_detected_devices;
CREATE POLICY "Users can manage their detected devices" ON user_detected_devices
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_favorite_games
DROP POLICY IF EXISTS "Users can manage own favorite games" ON user_favorite_games;
CREATE POLICY "Users can manage own favorite games" ON user_favorite_games
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_feature_overrides
DROP POLICY IF EXISTS "Users can view own feature overrides" ON user_feature_overrides;
CREATE POLICY "Users can view own feature overrides" ON user_feature_overrides
  FOR SELECT USING (user_id = (SELECT auth.uid()));

-- user_frames
DROP POLICY IF EXISTS "Users can manage own frames" ON user_frames;
CREATE POLICY "Users can manage own frames" ON user_frames
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_game_optimizations
DROP POLICY IF EXISTS "Users can manage their optimizations" ON user_game_optimizations;
CREATE POLICY "Users can manage their optimizations" ON user_game_optimizations
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_gaming_preferences
DROP POLICY IF EXISTS "Users can manage own gaming preferences" ON user_gaming_preferences;
CREATE POLICY "Users can manage own gaming preferences" ON user_gaming_preferences
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_installed_drivers
DROP POLICY IF EXISTS "Users can manage their driver info" ON user_installed_drivers;
CREATE POLICY "Users can manage their driver info" ON user_installed_drivers
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_inventory
DROP POLICY IF EXISTS "Users can view own inventory" ON user_inventory;
DROP POLICY IF EXISTS "Users can add to own inventory" ON user_inventory;
CREATE POLICY "Users can manage own inventory" ON user_inventory
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_linked_accounts
DROP POLICY IF EXISTS "Users can manage own linked accounts" ON user_linked_accounts;
CREATE POLICY "Users can manage own linked accounts" ON user_linked_accounts
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_metrics
DROP POLICY IF EXISTS "Users can view own metrics" ON user_metrics;
CREATE POLICY "Users can view own metrics" ON user_metrics
  FOR SELECT USING (user_id = (SELECT auth.uid()));

-- user_notification_preferences
DROP POLICY IF EXISTS "Users can manage own notification preferences" ON user_notification_preferences;
CREATE POLICY "Users can manage own notification preferences" ON user_notification_preferences
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_onboarding
DROP POLICY IF EXISTS "Users can manage own onboarding" ON user_onboarding;
CREATE POLICY "Users can manage own onboarding" ON user_onboarding
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_sessions
DROP POLICY IF EXISTS "Users can update own sessions" ON user_sessions;
DROP POLICY IF EXISTS "Users can insert own sessions" ON user_sessions;
CREATE POLICY "Users can manage own sessions" ON user_sessions
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_social_links
DROP POLICY IF EXISTS "Users can manage own social links" ON user_social_links;
CREATE POLICY "Users can manage own social links" ON user_social_links
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_widgets
DROP POLICY IF EXISTS "Users can manage own widgets" ON user_widgets;
CREATE POLICY "Users can manage own widgets" ON user_widgets
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- user_wishlist
DROP POLICY IF EXISTS "Users can manage own wishlist" ON user_wishlist;
CREATE POLICY "Users can manage own wishlist" ON user_wishlist
  FOR ALL USING (user_id = (SELECT auth.uid())) WITH CHECK (user_id = (SELECT auth.uid()));

-- ============================================
-- PART 2: FIX CRITICAL FUNCTIONS WITH search_path
-- Adds SET search_path = public for security
-- ============================================

-- Fix handle_new_user trigger function
CREATE OR REPLACE FUNCTION public.handle_new_user()
RETURNS TRIGGER
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
  INSERT INTO public.profiles (id, created_at)
  VALUES (NEW.id, NOW())
  ON CONFLICT (id) DO NOTHING;
  RETURN NEW;
END;
$$;

-- Fix update_updated_at_column
CREATE OR REPLACE FUNCTION public.update_updated_at_column()
RETURNS TRIGGER
LANGUAGE plpgsql
SET search_path = public
AS $$
BEGIN
  NEW.updated_at = NOW();
  RETURN NEW;
END;
$$;

-- Fix get_profile
CREATE OR REPLACE FUNCTION public.get_profile()
RETURNS TABLE (
  id UUID,
  username TEXT,
  display_name TEXT,
  avatar_url TEXT,
  subscription_tier TEXT,
  member_number TEXT,
  created_at TIMESTAMPTZ
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
  RETURN QUERY
  SELECT p.id, p.username, p.display_name, p.avatar_url,
         p.subscription_tier, p.member_number, p.created_at
  FROM profiles p
  WHERE p.id = auth.uid();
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
  UPDATE profiles
  SET
    display_name = COALESCE(p_display_name, display_name),
    avatar_url = COALESCE(p_avatar_url, avatar_url),
    updated_at = NOW()
  WHERE id = auth.uid();
  RETURN FOUND;
END;
$$;

-- Fix delete_account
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
  DELETE FROM user_inventory WHERE user_id = v_user_id;
  DELETE FROM notifications WHERE user_id = v_user_id;
  DELETE FROM user_sessions WHERE user_id = v_user_id;
  DELETE FROM profiles WHERE id = v_user_id;
  RETURN TRUE;
END;
$$;

-- Fix get_themes_with_access
CREATE OR REPLACE FUNCTION public.get_themes_with_access()
RETURNS TABLE (
  id UUID,
  name TEXT,
  description TEXT,
  preview_image_url TEXT,
  price_cents INTEGER,
  requires_subscription TEXT,
  has_access BOOLEAN
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
  v_user_id UUID;
  v_tier TEXT;
BEGIN
  v_user_id := auth.uid();
  SELECT subscription_tier INTO v_tier FROM profiles WHERE profiles.id = v_user_id;

  RETURN QUERY
  SELECT
    t.id, t.name, t.description, t.preview_image_url, t.price_cents, t.requires_subscription,
    CASE
      WHEN t.price_cents = 0 OR t.price_cents IS NULL THEN TRUE
      WHEN t.requires_subscription = 'pro' AND v_tier = 'pro' THEN TRUE
      WHEN EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'theme' AND ui.item_id = t.id) THEN TRUE
      ELSE FALSE
    END as has_access
  FROM themes t
  WHERE t.is_active = TRUE
  ORDER BY t.sort_order;
END;
$$;

-- Fix get_widgets_with_access
CREATE OR REPLACE FUNCTION public.get_widgets_with_access()
RETURNS TABLE (
  id UUID,
  name TEXT,
  description TEXT,
  preview_image_url TEXT,
  price_cents INTEGER,
  requires_subscription TEXT,
  has_access BOOLEAN
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
  v_user_id UUID;
  v_tier TEXT;
BEGIN
  v_user_id := auth.uid();
  SELECT subscription_tier INTO v_tier FROM profiles WHERE profiles.id = v_user_id;

  RETURN QUERY
  SELECT
    w.id, w.name, w.description, w.preview_image_url, w.price_cents, w.requires_subscription,
    CASE
      WHEN w.price_cents = 0 OR w.price_cents IS NULL THEN TRUE
      WHEN w.requires_subscription = 'pro' AND v_tier = 'pro' THEN TRUE
      WHEN EXISTS (SELECT 1 FROM user_inventory ui WHERE ui.user_id = v_user_id AND ui.item_type = 'widget' AND ui.item_id = w.id) THEN TRUE
      ELSE FALSE
    END as has_access
  FROM store_widgets w
  WHERE w.is_active = TRUE
  ORDER BY w.sort_order;
END;
$$;

-- Fix get_subscription_benefits
CREATE OR REPLACE FUNCTION public.get_subscription_benefits()
RETURNS TABLE (
  tier TEXT,
  can_use_pro_themes BOOLEAN,
  can_use_pro_widgets BOOLEAN,
  has_priority_support BOOLEAN
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
  v_tier TEXT;
BEGIN
  SELECT subscription_tier INTO v_tier FROM profiles WHERE id = auth.uid();
  IF v_tier = 'pro' THEN
    RETURN QUERY SELECT 'pro'::TEXT, TRUE, TRUE, TRUE;
  ELSE
    RETURN QUERY SELECT 'free'::TEXT, FALSE, FALSE, FALSE;
  END IF;
END;
$$;

-- Fix add_to_cart (handle your schema - check if price_at_add exists)
CREATE OR REPLACE FUNCTION public.add_to_cart(
  p_item_type TEXT,
  p_item_id UUID,
  p_price_cents INTEGER DEFAULT 0
)
RETURNS UUID
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
  v_cart_id UUID;
BEGIN
  INSERT INTO shopping_cart (user_id, item_type, item_id, price_at_add)
  VALUES (auth.uid(), p_item_type, p_item_id, p_price_cents)
  ON CONFLICT (user_id, item_type, item_id) DO NOTHING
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
  DELETE FROM shopping_cart WHERE id = p_cart_id AND user_id = auth.uid();
  RETURN FOUND;
END;
$$;

-- Fix get_cart
CREATE OR REPLACE FUNCTION public.get_cart()
RETURNS TABLE (
  cart_id UUID,
  item_type TEXT,
  item_id UUID,
  price_cents INTEGER,
  added_at TIMESTAMPTZ
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
  RETURN QUERY
  SELECT sc.id, sc.item_type, sc.item_id, sc.price_at_add, sc.added_at
  FROM shopping_cart sc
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
  SELECT COALESCE(SUM(price_at_add), 0) INTO v_total
  FROM shopping_cart WHERE user_id = auth.uid();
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
  INSERT INTO user_inventory (user_id, item_type, item_id)
  SELECT p_user_id, sc.item_type, sc.item_id
  FROM shopping_cart sc
  WHERE sc.user_id = p_user_id
  ON CONFLICT DO NOTHING;
  DELETE FROM shopping_cart WHERE user_id = p_user_id;
  RETURN TRUE;
END;
$$;

-- Fix upgrade_to_pro
CREATE OR REPLACE FUNCTION public.upgrade_to_pro(
  p_user_id UUID,
  p_expires_at TIMESTAMPTZ DEFAULT NULL,
  p_stripe_customer_id TEXT DEFAULT NULL
)
RETURNS BOOLEAN
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
  UPDATE profiles
  SET subscription_tier = 'pro', subscription_expires_at = p_expires_at, updated_at = NOW()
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
  UPDATE profiles
  SET subscription_tier = 'free', subscription_expires_at = NULL, updated_at = NOW()
  WHERE id = p_user_id;
  RETURN FOUND;
END;
$$;

-- Fix set_active_theme
CREATE OR REPLACE FUNCTION public.set_active_theme(p_theme_id UUID)
RETURNS BOOLEAN
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
  UPDATE profiles SET active_theme_id = p_theme_id, updated_at = NOW() WHERE id = auth.uid();
  RETURN FOUND;
END;
$$;

-- ============================================
-- PART 3: GRANT PERMISSIONS
-- ============================================
GRANT EXECUTE ON FUNCTION public.get_profile() TO authenticated;
GRANT EXECUTE ON FUNCTION public.update_profile(TEXT, TEXT) TO authenticated;
GRANT EXECUTE ON FUNCTION public.delete_account() TO authenticated;
GRANT EXECUTE ON FUNCTION public.get_themes_with_access() TO authenticated;
GRANT EXECUTE ON FUNCTION public.get_widgets_with_access() TO authenticated;
GRANT EXECUTE ON FUNCTION public.get_subscription_benefits() TO authenticated;
GRANT EXECUTE ON FUNCTION public.add_to_cart(TEXT, UUID, INTEGER) TO authenticated;
GRANT EXECUTE ON FUNCTION public.remove_from_cart(UUID) TO authenticated;
GRANT EXECUTE ON FUNCTION public.get_cart() TO authenticated;
GRANT EXECUTE ON FUNCTION public.get_cart_total() TO authenticated;
GRANT EXECUTE ON FUNCTION public.clear_cart() TO authenticated;
GRANT EXECUTE ON FUNCTION public.set_active_theme(UUID) TO authenticated;
GRANT EXECUTE ON FUNCTION public.process_payment_success(UUID, UUID, TEXT) TO service_role;
GRANT EXECUTE ON FUNCTION public.upgrade_to_pro(UUID, TIMESTAMPTZ, TEXT) TO service_role;
GRANT EXECUTE ON FUNCTION public.downgrade_to_free(UUID) TO service_role;

-- ============================================
-- DONE! Refresh Supabase dashboard to see reduced issues
-- ============================================
