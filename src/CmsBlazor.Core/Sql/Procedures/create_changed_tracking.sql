CREATE OR REPLACE PROCEDURE cms_schema.create_changed_tracking(
    p_entity_type VARCHAR(256),
    p_table_name VARCHAR(256),
    p_sql_with_only_ids TEXT,
    p_change_type VARCHAR(50),
    p_changed_by UUID DEFAULT NULL
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_tracking_id UUID;
    v_now TIMESTAMP WITH TIME ZONE := NOW();
    v_record RECORD;
    v_query TEXT;
    v_current_data JSONB;
    v_previous_data JSONB;
    v_original_values JSONB;
    v_changed_values JSONB;
    v_key TEXT;
BEGIN
    IF p_change_type NOT IN ('Deleted', 'Modified') THEN
        RAISE EXCEPTION 'p_change_type must be Deleted or Modified, got: %', p_change_type;
    END IF;

    -- Verify the target table implements IChangedTrackable
    IF NOT EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_name = p_table_name
          AND column_name = 'LastChangedTrackingId'
    ) THEN
        RAISE EXCEPTION 'Table % does not have LastChangedTrackingId column', p_table_name;
    END IF;

    -- Build query with the provided WHERE clause
    v_query := format('SELECT "Id", row_to_json(t.*) AS row_data FROM cms_schema.%I t WHERE "Id" IN (%s)', p_table_name, p_sql_with_only_ids);

    -- Process matching entities
    FOR v_record IN EXECUTE v_query
    LOOP
        v_tracking_id := gen_random_uuid();
        v_current_data := v_record.row_data::JSONB;

        IF p_change_type = 'Modified' THEN
            -- Get the last tracked data for this entity
            SELECT COALESCE(
                CASE WHEN ct."ChangedValues" IS NOT NULL
                     THEN (SELECT jsonb_object_agg(k, v) FROM jsonb_each(ct."OriginalValues"::JSONB) AS x(k, v))
                            || (SELECT jsonb_object_agg(k, v) FROM jsonb_each(ct."ChangedValues"::JSONB) AS x(k, v))
                     ELSE ct."OriginalValues"::JSONB
                END,
                v_current_data
            ) INTO v_previous_data
            FROM cms_schema."ChangedTrackings" ct
            WHERE ct."EntityId" = v_record."Id"
              AND ct."EntityType" = p_entity_type
            ORDER BY ct."CreatedDate" DESC
            LIMIT 1;

            -- Build diff: only keys where values differ
            v_original_values := '{}'::JSONB;
            v_changed_values := '{}'::JSONB;

            FOR v_key IN SELECT k FROM jsonb_object_keys(v_current_data) AS k
            LOOP
                IF v_current_data -> v_key IS DISTINCT FROM v_previous_data -> v_key THEN
                    v_original_values := v_original_values || jsonb_build_object(v_key, v_previous_data -> v_key);
                    v_changed_values := v_changed_values || jsonb_build_object(v_key, v_current_data -> v_key);
                END IF;
            END LOOP;

            -- Skip if nothing actually changed
            IF v_changed_values = '{}'::JSONB THEN
                CONTINUE;
            END IF;
        END IF;

        INSERT INTO cms_schema."ChangedTrackings" (
            "Id", "EntityId", "EntityType", "TableName", "ChangeType",
            "OriginalValues", "ChangedValues", "ChangedBy",
            "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy"
        ) VALUES (
            v_tracking_id,
            v_record."Id",
            p_entity_type,
            p_table_name,
            p_change_type,
            CASE WHEN p_change_type = 'Deleted' THEN v_record.row_data::TEXT
                 ELSE v_original_values::TEXT END,
            CASE WHEN p_change_type = 'Modified' THEN v_changed_values::TEXT
                 ELSE NULL END,
            p_changed_by,
            v_now, p_changed_by, v_now, p_changed_by
        );

        EXECUTE format(
            'UPDATE cms_schema.%I SET "LastChangedTrackingId" = $1 WHERE "Id" = $2',
            p_table_name
        ) USING v_tracking_id, v_record."Id";
    END LOOP;
END;
$$;
