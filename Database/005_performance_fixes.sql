-- OMNIA Performance Fixes
-- Fixes RLS auth_rls_initplan issues and duplicate indexes
-- Run this in Supabase SQL Editor

-- ============================================
-- FIX: RLS Policies - Use (select auth.uid()) instead of auth.uid()
-- This prevents re-evaluation per row, improving performance
-- ============================================

-- Drop and recreate all RLS policies with optimized auth.uid() calls

-- ============================================
-- user_profiles policies
-- ============================================
DROP POLICY IF EXISTS "Users can view own profile" ON user_profiles;
DROP POLICY IF EXISTS "Users can update own profile" ON user_profiles;
DROP POLICY IF EXISTS "Users can insert own profile" ON user_profiles;

CREATE POLICY "Users can view own profile" ON user_profiles
    FOR SELECT USING (id = (SELECT auth.uid()));

CREATE POLICY "Users can update own profile" ON user_profiles
    FOR UPDATE USING (id = (SELECT auth.uid()));

CREATE POLICY "Users can insert own profile" ON user_profiles
    FOR INSERT WITH CHECK (id = (SELECT auth.uid()));

-- ============================================
-- themes policies (public read, admin write)
-- ============================================
DROP POLICY IF EXISTS "Anyone can view active themes" ON themes;
DROP POLICY IF EXISTS "Themes are viewable by everyone" ON themes;

CREATE POLICY "Anyone can view active themes" ON themes
    FOR SELECT USING (is_active = true);

-- ============================================
-- widgets policies (public read, admin write)
-- ============================================
DROP POLICY IF EXISTS "Anyone can view active widgets" ON widgets;
DROP POLICY IF EXISTS "Widgets are viewable by everyone" ON widgets;

CREATE POLICY "Anyone can view active widgets" ON widgets
    FOR SELECT USING (is_active = true);

-- ============================================
-- user_inventory policies
-- ============================================
DROP POLICY IF EXISTS "Users can view own inventory" ON user_inventory;
DROP POLICY IF EXISTS "Users can insert own inventory" ON user_inventory;
DROP POLICY IF EXISTS "Service role can manage inventory" ON user_inventory;

CREATE POLICY "Users can view own inventory" ON user_inventory
    FOR SELECT USING (user_id = (SELECT auth.uid()));

-- Service role handles inserts via functions
CREATE POLICY "Service role can manage inventory" ON user_inventory
    FOR ALL USING (auth.role() = 'service_role');

-- ============================================
-- shopping_cart policies
-- ============================================
DROP POLICY IF EXISTS "Users can view own cart" ON shopping_cart;
DROP POLICY IF EXISTS "Users can insert into own cart" ON shopping_cart;
DROP POLICY IF EXISTS "Users can delete from own cart" ON shopping_cart;
DROP POLICY IF EXISTS "Users can manage own cart" ON shopping_cart;

-- Single permissive policy instead of multiple
CREATE POLICY "Users can manage own cart" ON shopping_cart
    FOR ALL USING (user_id = (SELECT auth.uid()))
    WITH CHECK (user_id = (SELECT auth.uid()));

-- ============================================
-- orders policies
-- ============================================
DROP POLICY IF EXISTS "Users can view own orders" ON orders;
DROP POLICY IF EXISTS "Users can insert own orders" ON orders;
DROP POLICY IF EXISTS "Service role can manage orders" ON orders;

CREATE POLICY "Users can view own orders" ON orders
    FOR SELECT USING (user_id = (SELECT auth.uid()));

CREATE POLICY "Service role can manage orders" ON orders
    FOR ALL USING (auth.role() = 'service_role');

-- ============================================
-- order_items policies
-- ============================================
DROP POLICY IF EXISTS "Users can view own order items" ON order_items;
DROP POLICY IF EXISTS "Service role can manage order items" ON order_items;

CREATE POLICY "Users can view own order items" ON order_items
    FOR SELECT USING (
        order_id IN (SELECT id FROM orders WHERE user_id = (SELECT auth.uid()))
    );

CREATE POLICY "Service role can manage order items" ON order_items
    FOR ALL USING (auth.role() = 'service_role');

-- ============================================
-- user_dashboard_widgets policies
-- ============================================
DROP POLICY IF EXISTS "Users can view own dashboard widgets" ON user_dashboard_widgets;
DROP POLICY IF EXISTS "Users can insert own dashboard widgets" ON user_dashboard_widgets;
DROP POLICY IF EXISTS "Users can update own dashboard widgets" ON user_dashboard_widgets;
DROP POLICY IF EXISTS "Users can delete own dashboard widgets" ON user_dashboard_widgets;
DROP POLICY IF EXISTS "Users can manage own dashboard widgets" ON user_dashboard_widgets;

-- Single permissive policy instead of multiple
CREATE POLICY "Users can manage own dashboard widgets" ON user_dashboard_widgets
    FOR ALL USING (user_id = (SELECT auth.uid()))
    WITH CHECK (user_id = (SELECT auth.uid()));

-- ============================================
-- FIX: Remove duplicate indexes
-- ============================================

-- Check and drop duplicate indexes if they exist
-- The linter flagged these as duplicates of primary key or unique constraints

-- user_profiles: id is already PK
DROP INDEX IF EXISTS user_profiles_id_idx;
DROP INDEX IF EXISTS idx_user_profiles_id;

-- themes: id is already PK
DROP INDEX IF EXISTS themes_id_idx;
DROP INDEX IF EXISTS idx_themes_id;

-- widgets: id is already PK
DROP INDEX IF EXISTS widgets_id_idx;
DROP INDEX IF EXISTS idx_widgets_id;

-- user_inventory: check for duplicates
DROP INDEX IF EXISTS user_inventory_id_idx;
DROP INDEX IF EXISTS idx_user_inventory_id;

-- shopping_cart: check for duplicates
DROP INDEX IF EXISTS shopping_cart_id_idx;
DROP INDEX IF EXISTS idx_shopping_cart_id;

-- orders: check for duplicates
DROP INDEX IF EXISTS orders_id_idx;
DROP INDEX IF EXISTS idx_orders_id;

-- order_items: check for duplicates
DROP INDEX IF EXISTS order_items_id_idx;
DROP INDEX IF EXISTS idx_order_items_id;

-- ============================================
-- ADD: Useful indexes that should exist
-- ============================================

-- Index for faster user lookups
CREATE INDEX IF NOT EXISTS idx_user_profiles_stripe_customer ON user_profiles(stripe_customer_id) WHERE stripe_customer_id IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_user_profiles_subscription ON user_profiles(subscription_tier);

-- Index for faster inventory lookups
CREATE INDEX IF NOT EXISTS idx_user_inventory_user ON user_inventory(user_id);
CREATE INDEX IF NOT EXISTS idx_user_inventory_item ON user_inventory(item_type, item_id);

-- Index for faster cart lookups
CREATE INDEX IF NOT EXISTS idx_shopping_cart_user ON shopping_cart(user_id);

-- Index for faster order lookups
CREATE INDEX IF NOT EXISTS idx_orders_user ON orders(user_id);
CREATE INDEX IF NOT EXISTS idx_orders_status ON orders(status);

-- Index for faster order items lookups
CREATE INDEX IF NOT EXISTS idx_order_items_order ON order_items(order_id);

-- Index for dashboard widget positions
CREATE INDEX IF NOT EXISTS idx_dashboard_widgets_user ON user_dashboard_widgets(user_id);

-- ============================================
-- ANALYZE tables to update statistics
-- ============================================
ANALYZE user_profiles;
ANALYZE themes;
ANALYZE widgets;
ANALYZE user_inventory;
ANALYZE shopping_cart;
ANALYZE orders;
ANALYZE order_items;
ANALYZE user_dashboard_widgets;
