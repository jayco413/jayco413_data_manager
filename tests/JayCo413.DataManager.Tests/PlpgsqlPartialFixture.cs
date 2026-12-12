namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// A PostgreSQL migration partial built to break naive SQL handling: dollar-quoted plpgsql bodies (plain and
    /// tagged, one nesting the other), <c>:=</c> assignments, a <c>DO</c> block, <c>@</c> inside strings and comments,
    /// the <c>@&gt;</c> operator outside any body, a semicolon inside a string, and
    /// <c>SECURITY DEFINER ... SET search_path</c>.
    /// </summary>
    internal static class PlpgsqlPartialFixture
    {
        /// <summary>
        /// The placeholder replaced with the throwaway schema name before the partial runs.
        /// </summary>
        public const string SchemaPlaceholder = "__SCHEMA__";

        /// <summary>
        /// The partial file name, in the <c>SqlPartialLoader</c> naming pattern.
        /// </summary>
        public const string PartialFileName = "001_contact_note_functions.sql";

        /// <summary>
        /// The exact body of <c>contact_note_add</c>, as PostgreSQL stores it in <c>pg_proc.prosrc</c>.
        /// </summary>
        public const string ContactNoteAddBody = """

DECLARE
    v_contact_note_id bigint;
    v_label text := 'owner@example.test';
BEGIN
    IF position('@' in p_email_address) = 0 THEN
        RAISE EXCEPTION 'email address % has no @', p_email_address;
    END IF;

    v_label := v_label || ':' || p_actor_name;

    INSERT INTO contact_note (email_address, note_document, created_by, modified_by)
    VALUES (p_email_address, p_note_document || jsonb_build_object('label', v_label), p_actor_name, p_actor_name)
    RETURNING contact_note_id INTO v_contact_note_id;

    RETURN v_contact_note_id;
END;

""";

        /// <summary>
        /// The partial text with <see cref="SchemaPlaceholder"/> still in place.
        /// </summary>
        public const string Template = """
-- Proves plpgsql survives SqlScriptExecutor; a semicolon and an @at sign in this comment are harmless.
CREATE TABLE contact_note (
    contact_note_id bigint GENERATED ALWAYS AS IDENTITY,
    email_address text NOT NULL,
    note_document jsonb NOT NULL DEFAULT '{}'::jsonb,
    created_by text NOT NULL,
    created_date timestamptz NOT NULL DEFAULT now(),
    modified_by text NOT NULL,
    modified_date timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_contact_note PRIMARY KEY (contact_note_id)
);

CREATE INDEX ix_contact_note_note_document ON contact_note USING gin (note_document);

CREATE FUNCTION contact_note_add(p_email_address text, p_note_document jsonb, p_actor_name text)
RETURNS bigint
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog, __SCHEMA__
AS $$
DECLARE
    v_contact_note_id bigint;
    v_label text := 'owner@example.test';
BEGIN
    IF position('@' in p_email_address) = 0 THEN
        RAISE EXCEPTION 'email address % has no @', p_email_address;
    END IF;

    v_label := v_label || ':' || p_actor_name;

    INSERT INTO contact_note (email_address, note_document, created_by, modified_by)
    VALUES (p_email_address, p_note_document || jsonb_build_object('label', v_label), p_actor_name, p_actor_name)
    RETURNING contact_note_id INTO v_contact_note_id;

    RETURN v_contact_note_id;
END;
$$;

REVOKE EXECUTE ON FUNCTION contact_note_add(text, jsonb, text) FROM PUBLIC;

COMMENT ON FUNCTION contact_note_add(text, jsonb, text) IS 'Adds a note; addresses look like caller@example.test';

CREATE FUNCTION contact_note_describe(p_contact_note_id bigint)
RETURNS text
LANGUAGE plpgsql
STABLE
SET search_path = pg_catalog, __SCHEMA__
AS $body$
DECLARE
    v_text text;
BEGIN
    -- A $$-quoted literal nested inside a tagged body.
    SELECT email_address || $$ <at> $$ || (note_document ->> 'label') INTO v_text
    FROM contact_note
    WHERE contact_note_id = p_contact_note_id;

    RETURN v_text;
END;
$body$;

CREATE VIEW seed_contact_note AS
SELECT contact_note_id, email_address
FROM contact_note
WHERE note_document @> '{"kind": "seed"}'::jsonb;

DO $$
DECLARE
    v_id bigint;
BEGIN
    v_id := contact_note_add('seed@example.test', '{"kind": "seed"}'::jsonb, 'system:migration');

    IF NOT EXISTS (SELECT 1 FROM seed_contact_note WHERE contact_note_id = v_id) THEN
        RAISE EXCEPTION 'seed row % missing', v_id;
    END IF;
END
$$;
""";

        /// <summary>
        /// Returns the partial text for one schema.
        /// </summary>
        /// <param name="schemaName">The schema the functions pin in their <c>search_path</c>.</param>
        /// <returns>The runnable partial text.</returns>
        public static string ForSchema(string schemaName)
        {
            return Template.Replace(SchemaPlaceholder, schemaName, StringComparison.Ordinal);
        }
    }
}
