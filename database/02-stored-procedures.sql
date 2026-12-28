-- ============================================================================
-- Fresh Market - Oracle PL/SQL Packages & Stored Procedures
-- ============================================================================

-- 1. Package Specification
CREATE OR REPLACE PACKAGE pkg_fresh_market AS

    -- جلب المنتجات مع فلترة اختيارية حسب القسم ونطاق السعر
    PROCEDURE sp_get_products (
        p_category_id IN NUMBER DEFAULT NULL,
        p_min_price   IN NUMBER DEFAULT NULL,
        p_max_price   IN NUMBER DEFAULT NULL,
        p_cursor      OUT SYS_REFCURSOR
    );

    -- إنشاء طلب جديد وخصم الكميات تلقائياً من المخزون بنظام FEFO (الأقرب انتهاءً أولاً)
    PROCEDURE sp_create_order (
        p_order_number     IN VARCHAR2,
        p_customer_name    IN VARCHAR2,
        p_phone_number     IN VARCHAR2,
        p_delivery_address IN VARCHAR2,
        p_total_amount     IN NUMBER,
        p_payment_method   IN VARCHAR2,
        p_user_id          IN NUMBER DEFAULT NULL,
        p_order_id         OUT NUMBER
    );

    -- إضافة عنصر للطلب وخصم الكمية من دفعات المخزون المتاحة
    PROCEDURE sp_add_order_item (
        p_order_id   IN NUMBER,
        p_product_id IN NUMBER,
        p_quantity   IN NUMBER,
        p_unit_price IN NUMBER
    );

    -- إضافة دفعة مخزون جديدة لمنتج معين (Admin Inventory)
    PROCEDURE sp_add_stock_batch (
        p_product_id      IN NUMBER,
        p_quantity        IN NUMBER,
        p_expiration_date IN DATE DEFAULT NULL
    );

    -- تحديث حالة الطلب من لوحة الأدمن
    PROCEDURE sp_update_order_status (
        p_order_id IN NUMBER,
        p_status   IN VARCHAR2
    );

    -- إحصائيات لوحة تحكم الأدمن (Admin Dashboard Overview)
    PROCEDURE sp_get_dashboard_stats (
        p_total_products    OUT NUMBER,
        p_total_orders      OUT NUMBER,
        p_pending_orders    OUT NUMBER,
        p_total_revenue     OUT NUMBER,
        p_low_stock_count   OUT NUMBER
    );

END pkg_fresh_market;
/

-- 2. Package Body
CREATE OR REPLACE PACKAGE BODY pkg_fresh_market AS

    PROCEDURE sp_get_products (
        p_category_id IN NUMBER DEFAULT NULL,
        p_min_price   IN NUMBER DEFAULT NULL,
        p_max_price   IN NUMBER DEFAULT NULL,
        p_cursor      OUT SYS_REFCURSOR
    ) AS
    BEGIN
        OPEN p_cursor FOR
            SELECT 
                p.product_id,
                p.product_name,
                p.description,
                p.price,
                p.image_url,
                p.min_stock_level,
                p.is_featured,
                c.category_name,
                u.unit_name,
                u.unit_symbol,
                NVL((
                    SELECT SUM(b.quantity)
                    FROM product_batches b
                    WHERE b.product_id = p.product_id
                      AND (b.expiration_date IS NULL OR b.expiration_date >= TRUNC(SYSDATE))
                ), 0) AS available_stock
            FROM products p
            JOIN categories c ON p.category_id = c.category_id
            JOIN units u ON p.unit_id = u.unit_id
            WHERE (p_category_id IS NULL OR p.category_id = p_category_id)
              AND (p_min_price IS NULL OR p.price >= p_min_price)
              AND (p_max_price IS NULL OR p.price <= p_max_price)
            ORDER BY p.is_featured DESC, p.product_id ASC;
    END sp_get_products;

    PROCEDURE sp_create_order (
        p_order_number     IN VARCHAR2,
        p_customer_name    IN VARCHAR2,
        p_phone_number     IN VARCHAR2,
        p_delivery_address IN VARCHAR2,
        p_total_amount     IN NUMBER,
        p_payment_method   IN VARCHAR2,
        p_user_id          IN NUMBER DEFAULT NULL,
        p_order_id         OUT NUMBER
    ) AS
    BEGIN
        INSERT INTO orders (
            order_number,
            customer_name,
            phone_number,
            delivery_address,
            total_amount,
            payment_method,
            status,
            order_date,
            user_id
        ) VALUES (
            p_order_number,
            p_customer_name,
            p_phone_number,
            p_delivery_address,
            p_total_amount,
            NVL(p_payment_method, 'Cash on Delivery'),
            'Pending',
            SYSDATE,
            p_user_id
        )
        RETURNING order_id INTO p_order_id;
    END sp_create_order;

    PROCEDURE sp_add_order_item (
        p_order_id   IN NUMBER,
        p_product_id IN NUMBER,
        p_quantity   IN NUMBER,
        p_unit_price IN NUMBER
    ) AS
        v_remaining NUMBER := p_quantity;
        v_deduct    NUMBER;
    BEGIN
        -- إدخال تفاصيل العنصر في جدول ORDER_ITEMS
        INSERT INTO order_items (order_id, product_id, quantity, unit_price)
        VALUES (p_order_id, p_product_id, p_quantity, p_unit_price);

        -- خصم الكمية من الدفعات الصالحة حسب الأقرب انتهاءً (FEFO)
        FOR batch_rec IN (
            SELECT batch_id, quantity
            FROM product_batches
            WHERE product_id = p_product_id
              AND quantity > 0
              AND (expiration_date IS NULL OR expiration_date >= TRUNC(SYSDATE))
            ORDER BY expiration_date ASC NULLS LAST, batch_id ASC
            FOR UPDATE
        ) LOOP
            EXIT WHEN v_remaining <= 0;

            IF batch_rec.quantity >= v_remaining THEN
                v_deduct := v_remaining;
            ELSE
                v_deduct := batch_rec.quantity;
            END IF;

            UPDATE product_batches
            SET quantity = quantity - v_deduct
            WHERE batch_id = batch_rec.batch_id;

            v_remaining := v_remaining - v_deduct;
        END LOOP;

        IF v_remaining > 0 THEN
            RAISE_APPLICATION_ERROR(-20001, 'الكمية المتوفرة في المخزون غير كافية للمنتج رقم: ' || p_product_id);
        END IF;
    END sp_add_order_item;

    PROCEDURE sp_add_stock_batch (
        p_product_id      IN NUMBER,
        p_quantity        IN NUMBER,
        p_expiration_date IN DATE DEFAULT NULL
    ) AS
    BEGIN
        INSERT INTO product_batches (product_id, quantity, expiration_date, received_date)
        VALUES (p_product_id, p_quantity, p_expiration_date, SYSDATE);
        COMMIT;
    END sp_add_stock_batch;

    PROCEDURE sp_update_order_status (
        p_order_id IN NUMBER,
        p_status   IN VARCHAR2
    ) AS
    BEGIN
        UPDATE orders
        SET status = p_status
        WHERE order_id = p_order_id;
        COMMIT;
    END sp_update_order_status;

    PROCEDURE sp_get_dashboard_stats (
        p_total_products    OUT NUMBER,
        p_total_orders      OUT NUMBER,
        p_pending_orders    OUT NUMBER,
        p_total_revenue     OUT NUMBER,
        p_low_stock_count   OUT NUMBER
    ) AS
    BEGIN
        SELECT COUNT(*) INTO p_total_products FROM products;
        SELECT COUNT(*) INTO p_total_orders FROM orders;
        SELECT COUNT(*) INTO p_pending_orders FROM orders WHERE status = 'Pending';
        SELECT NVL(SUM(total_amount), 0) INTO p_total_revenue FROM orders WHERE status <> 'Cancelled';

        SELECT COUNT(*) INTO p_low_stock_count
        FROM products p
        WHERE NVL((
            SELECT SUM(b.quantity)
            FROM product_batches b
            WHERE b.product_id = p.product_id
              AND (b.expiration_date IS NULL OR b.expiration_date >= TRUNC(SYSDATE))
        ), 0) <= p.min_stock_level;
    END sp_get_dashboard_stats;

END pkg_fresh_market;
/