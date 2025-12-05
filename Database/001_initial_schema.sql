-- ============================================
-- OMNIA V1.0.0 - Initial Database Schema
-- Run this in Supabase SQL Editor
-- ============================================

-- Enable UUID extension (usually already enabled)
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- ============================================
-- 1. USER PROFILES
-- Extends Supabase Auth with app-specific data
-- ============================================
CREATE TABLE IF NOT EXISTS user_profiles (
  id UUID PRIMARY KEY REFERENCES auth.users(id) ON DELETE CASCADE,
  display_name TEXT,
  avatar_url TEXT,
  subscription_tier TEXT DEFAULT 'free' CHECK (subscription_tier IN ('free', 'pro')),
  subscription_expires_at TIMESTAMPTZ,
  stripe_customer_id TEXT,
  active_theme_id UUID,
  created_at TIMESTAMPTZ DEFAULT NOW(),
  updated_at TIMESTAMPTZ DEFAULT NOW()
);

-- Enable RLS
ALTER TABLE user_profiles ENABLE ROW LEVEL SECURITY;

-- Users can read their own profile
CREATE POLICY "Users can read own profile" ON user_profiles
  FOR SELECT USING (auth.uid() = id);

-- Users can update their own profile
CREATE POLICY "Users can update own profile" ON user_profiles
  FOR UPDATE USING (auth.uid() = id);

-- Users can insert their own profile (on signup)
CREATE POLICY "Users can insert own profile" ON user_profiles
  FOR INSERT WITH CHECK (auth.uid() = id);

-- ============================================
-- 2. THEMES
-- Store themes available for purchase/use
-- ============================================
CREATE TABLE IF NOT EXISTS themes (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  name TEXT NOT NULL,
  description TEXT,
  preview_image_url TEXT,
  theme_data JSONB DEFAULT '{
    "primary": "#6366F1",
    "secondary": "#8B5CF6",
    "accent": "#EC4899",
    "background": "#0F0F0F",
    "surface": "#1A1A1A",
    "text": "#FFFFFF",
    "textSecondary": "#A0A0B0"
  }'::jsonb,
  price_cents INTEGER DEFAULT 0,
  requires_subscription TEXT CHECK (requires_subscription IN (NULL, 'pro')),
  is_default BOOLEAN DEFAULT FALSE,
  is_active BOOLEAN DEFAULT TRUE,
  sort_order INTEGER DEFAULT 0,
  created_at TIMESTAMPTZ DEFAULT NOW()
);

-- Enable RLS - themes are publicly readable
ALTER TABLE themes ENABLE ROW LEVEL SECURITY;

CREATE POLICY "Themes are publicly readable" ON themes
  FOR SELECT USING (is_active = true);

-- ============================================
-- 3. WIDGETS
-- Dashboard widgets available for purchase/use
-- ============================================
CREATE TABLE IF NOT EXISTS widgets (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  name TEXT NOT NULL,
  description TEXT,
  widget_type TEXT NOT NULL, -- 'clock', 'weather', 'system_stats', etc.
  category TEXT DEFAULT 'utility', -- 'utility', 'gaming', 'system'
  preview_image_url TEXT,
  price_cents INTEGER DEFAULT 0,
  requires_subscription TEXT CHECK (requires_subscription IN (NULL, 'pro')),
  default_width INTEGER DEFAULT 2,
  default_height INTEGER DEFAULT 2,
  min_width INTEGER DEFAULT 1,
  min_height INTEGER DEFAULT 1,
  max_width INTEGER DEFAULT 4,
  max_height INTEGER DEFAULT 4,
  is_active BOOLEAN DEFAULT TRUE,
  sort_order INTEGER DEFAULT 0,
  created_at TIMESTAMPTZ DEFAULT NOW()
);

-- Enable RLS - widgets are publicly readable
ALTER TABLE widgets ENABLE ROW LEVEL SECURITY;

CREATE POLICY "Widgets are publicly readable" ON widgets
  FOR SELECT USING (is_active = true);

-- ============================================
-- 4. USER INVENTORY
-- Tracks items owned by users
-- ============================================
CREATE TABLE IF NOT EXISTS user_inventory (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
  item_type TEXT NOT NULL CHECK (item_type IN ('theme', 'widget')),
  item_id UUID NOT NULL,
  purchased_at TIMESTAMPTZ DEFAULT NOW(),
  UNIQUE(user_id, item_type, item_id)
);

-- Enable RLS
ALTER TABLE user_inventory ENABLE ROW LEVEL SECURITY;

CREATE POLICY "Users can read own inventory" ON user_inventory
  FOR SELECT USING (auth.uid() = user_id);

CREATE POLICY "Users can insert own inventory" ON user_inventory
  FOR INSERT WITH CHECK (auth.uid() = user_id);

-- ============================================
-- 5. SHOPPING CART
-- Temporary cart for checkout
-- ============================================
CREATE TABLE IF NOT EXISTS shopping_cart (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
  item_type TEXT NOT NULL CHECK (item_type IN ('theme', 'widget')),
  item_id UUID NOT NULL,
  price_at_add INTEGER NOT NULL,
  added_at TIMESTAMPTZ DEFAULT NOW(),
  UNIQUE(user_id, item_type, item_id)
);

-- Enable RLS
ALTER TABLE shopping_cart ENABLE ROW LEVEL SECURITY;

CREATE POLICY "Users can manage own cart" ON shopping_cart
  FOR ALL USING (auth.uid() = user_id);

-- ============================================
-- 6. ORDERS
-- Purchase history
-- ============================================
CREATE TABLE IF NOT EXISTS orders (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
  stripe_payment_intent_id TEXT,
  stripe_checkout_session_id TEXT,
  total_cents INTEGER NOT NULL,
  status TEXT DEFAULT 'pending' CHECK (status IN ('pending', 'completed', 'failed', 'refunded')),
  created_at TIMESTAMPTZ DEFAULT NOW(),
  completed_at TIMESTAMPTZ
);

-- Enable RLS
ALTER TABLE orders ENABLE ROW LEVEL SECURITY;

CREATE POLICY "Users can read own orders" ON orders
  FOR SELECT USING (auth.uid() = user_id);

-- ============================================
-- 7. ORDER ITEMS
-- Individual items in an order
-- ============================================
CREATE TABLE IF NOT EXISTS order_items (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  order_id UUID NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
  item_type TEXT NOT NULL CHECK (item_type IN ('theme', 'widget', 'subscription')),
  item_id UUID,
  item_name TEXT NOT NULL,
  price_cents INTEGER NOT NULL
);

-- Enable RLS
ALTER TABLE order_items ENABLE ROW LEVEL SECURITY;

CREATE POLICY "Users can read own order items" ON order_items
  FOR SELECT USING (
    EXISTS (
      SELECT 1 FROM orders WHERE orders.id = order_items.order_id AND orders.user_id = auth.uid()
    )
  );

-- ============================================
-- 8. USER DASHBOARD WIDGETS
-- User's placed widgets on their dashboard
-- ============================================
CREATE TABLE IF NOT EXISTS user_dashboard_widgets (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
  widget_id UUID NOT NULL REFERENCES widgets(id) ON DELETE CASCADE,
  grid_x INTEGER DEFAULT 0,
  grid_y INTEGER DEFAULT 0,
  width INTEGER DEFAULT 2,
  height INTEGER DEFAULT 2,
  custom_config JSONB DEFAULT '{}'::jsonb,
  is_visible BOOLEAN DEFAULT TRUE,
  sort_order INTEGER DEFAULT 0,
  created_at TIMESTAMPTZ DEFAULT NOW(),
  UNIQUE(user_id, widget_id)
);

-- Enable RLS
ALTER TABLE user_dashboard_widgets ENABLE ROW LEVEL SECURITY;

CREATE POLICY "Users can manage own dashboard widgets" ON user_dashboard_widgets
  FOR ALL USING (auth.uid() = user_id);

-- ============================================
-- INDEXES for performance
-- ============================================
CREATE INDEX IF NOT EXISTS idx_user_inventory_user_id ON user_inventory(user_id);
CREATE INDEX IF NOT EXISTS idx_user_inventory_item ON user_inventory(item_type, item_id);
CREATE INDEX IF NOT EXISTS idx_shopping_cart_user_id ON shopping_cart(user_id);
CREATE INDEX IF NOT EXISTS idx_orders_user_id ON orders(user_id);
CREATE INDEX IF NOT EXISTS idx_orders_status ON orders(status);
CREATE INDEX IF NOT EXISTS idx_user_dashboard_widgets_user_id ON user_dashboard_widgets(user_id);

-- ============================================
-- TRIGGER: Auto-create user profile on signup
-- ============================================
CREATE OR REPLACE FUNCTION public.handle_new_user()
RETURNS TRIGGER AS $$
BEGIN
  INSERT INTO public.user_profiles (id, display_name, created_at)
  VALUES (
    NEW.id,
    COALESCE(NEW.raw_user_meta_data->>'display_name', split_part(NEW.email, '@', 1)),
    NOW()
  );
  RETURN NEW;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- Drop existing trigger if exists
DROP TRIGGER IF EXISTS on_auth_user_created ON auth.users;

-- Create trigger
CREATE TRIGGER on_auth_user_created
  AFTER INSERT ON auth.users
  FOR EACH ROW EXECUTE FUNCTION public.handle_new_user();

-- ============================================
-- TRIGGER: Update updated_at timestamp
-- ============================================
CREATE OR REPLACE FUNCTION public.update_updated_at()
RETURNS TRIGGER AS $$
BEGIN
  NEW.updated_at = NOW();
  RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER update_user_profiles_updated_at
  BEFORE UPDATE ON user_profiles
  FOR EACH ROW EXECUTE FUNCTION public.update_updated_at();

-- ============================================
-- INSERT DEFAULT DATA
-- ============================================

-- Default theme (free, everyone gets it)
INSERT INTO themes (name, description, price_cents, is_default, sort_order, theme_data) VALUES
('Midnight', 'The default OMNIA dark theme', 0, true, 0, '{
  "primary": "#6366F1",
  "secondary": "#8B5CF6",
  "accent": "#EC4899",
  "background": "#0F0F0F",
  "surface": "#1A1A1A",
  "text": "#FFFFFF",
  "textSecondary": "#A0A0B0"
}'::jsonb),
('Ocean', 'Cool blue tones for a calm experience', 0, false, 1, '{
  "primary": "#0EA5E9",
  "secondary": "#06B6D4",
  "accent": "#14B8A6",
  "background": "#0C1222",
  "surface": "#1E293B",
  "text": "#F8FAFC",
  "textSecondary": "#94A3B8"
}'::jsonb),
('Ember', 'Warm orange and red gaming vibes', 299, false, 2, '{
  "primary": "#F97316",
  "secondary": "#EF4444",
  "accent": "#FBBF24",
  "background": "#1C1210",
  "surface": "#292018",
  "text": "#FFF7ED",
  "textSecondary": "#FDBA74"
}'::jsonb),
('Neon', 'Cyberpunk-inspired neon colors', 499, false, 3, '{
  "primary": "#22D3EE",
  "secondary": "#E879F9",
  "accent": "#4ADE80",
  "background": "#09090B",
  "surface": "#18181B",
  "text": "#FAFAFA",
  "textSecondary": "#A1A1AA"
}'::jsonb),
('Stealth', 'Minimal dark theme for focus', 0, false, 4, '{
  "primary": "#71717A",
  "secondary": "#A1A1AA",
  "accent": "#F4F4F5",
  "background": "#09090B",
  "surface": "#18181B",
  "text": "#FAFAFA",
  "textSecondary": "#71717A"
}'::jsonb),
('Royal', 'Premium gold and purple theme', 0, false, 5, '{
  "primary": "#A855F7",
  "secondary": "#D4AF37",
  "accent": "#F472B6",
  "background": "#0D0B14",
  "surface": "#1A1625",
  "text": "#FAF5FF",
  "textSecondary": "#C4B5FD"
}'::jsonb)
ON CONFLICT DO NOTHING;

-- Set Royal theme to require Pro subscription
UPDATE themes SET requires_subscription = 'pro' WHERE name = 'Royal';

-- Default widgets (free)
INSERT INTO widgets (name, description, widget_type, category, price_cents, default_width, default_height, sort_order) VALUES
('Clock', 'Display current time with customizable format', 'clock', 'utility', 0, 2, 1, 0),
('System Stats', 'CPU, RAM, and GPU usage at a glance', 'system_stats', 'system', 0, 2, 2, 1),
('Recent Games', 'Quick access to recently played games', 'recent_games', 'gaming', 0, 3, 2, 2),
('Quick Launch', 'Pin your favorite games for instant access', 'quick_launch', 'gaming', 0, 2, 2, 3),
('Weather', 'Current weather and forecast', 'weather', 'utility', 299, 2, 2, 4),
('Notes', 'Quick notes and reminders', 'notes', 'utility', 199, 2, 2, 5),
('Game Stats', 'Your gaming statistics and playtime', 'game_stats', 'gaming', 0, 2, 2, 6),
('Performance Monitor', 'Real-time FPS and performance graphs', 'performance', 'system', 0, 3, 2, 7)
ON CONFLICT DO NOTHING;

-- Set some widgets as Pro-only
UPDATE widgets SET requires_subscription = 'pro' WHERE name IN ('Weather', 'Notes');

-- ============================================
-- DONE! Run the RPC functions next (002_rpc_functions.sql)
-- ============================================
