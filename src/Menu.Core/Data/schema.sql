CREATE TABLE IF NOT EXISTS schema_version (version integer PRIMARY KEY, applied_at timestamptz NOT NULL DEFAULT now());

CREATE TABLE IF NOT EXISTS menus (
    id uuid PRIMARY KEY,
    edit_token_hash bytea NOT NULL UNIQUE,
    status text NOT NULL CHECK (status IN ('processing', 'review', 'failed', 'published', 'taken_down')),
    language text NOT NULL DEFAULT 'en',
    file_kind text NOT NULL CHECK (file_kind IN ('pdf', 'images', 'sample')),
    page_count integer NOT NULL DEFAULT 0,
    source_text text,
    extractor text,
    model text,
    neurons integer NOT NULL DEFAULT 0,
    input_tokens integer NOT NULL DEFAULT 0,
    output_tokens integer NOT NULL DEFAULT 0,
    extraction_ms integer,
    draft jsonb,
    published jsonb,
    slug text UNIQUE,
    theme text NOT NULL DEFAULT 'paper',
    accent text NOT NULL DEFAULT '#9a3412',
    indexable boolean NOT NULL DEFAULT false,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    published_at timestamptz,
    files_deleted_at timestamptz,
    taken_down_reason text
);

CREATE TABLE IF NOT EXISTS menu_files (
    menu_id uuid NOT NULL REFERENCES menus (id) ON DELETE CASCADE,
    idx integer NOT NULL,
    content_type text NOT NULL,
    data bytea NOT NULL,
    PRIMARY KEY (menu_id, idx)
);

CREATE TABLE IF NOT EXISTS page_images (
    menu_id uuid NOT NULL REFERENCES menus (id) ON DELETE CASCADE,
    page integer NOT NULL,
    data bytea NOT NULL,
    PRIMARY KEY (menu_id, page)
);

CREATE TABLE IF NOT EXISTS jobs (
    id uuid PRIMARY KEY,
    menu_id uuid NOT NULL REFERENCES menus (id) ON DELETE CASCADE,
    kind text NOT NULL CHECK (kind IN ('extract', 'translate')),
    target_language text,
    status text NOT NULL CHECK (status IN ('queued', 'running', 'done', 'failed')),
    stage text NOT NULL DEFAULT 'queued',
    attempts integer NOT NULL DEFAULT 0,
    run_after timestamptz NOT NULL DEFAULT now(),
    locked_until timestamptz,
    created_at timestamptz NOT NULL DEFAULT now(),
    finished_at timestamptz,
    error_code text,
    error_message text
);

CREATE INDEX IF NOT EXISTS jobs_queue_idx ON jobs (run_after) WHERE status IN ('queued', 'running');
CREATE INDEX IF NOT EXISTS jobs_menu_idx ON jobs (menu_id, created_at DESC);

CREATE TABLE IF NOT EXISTS reports (
    id uuid PRIMARY KEY,
    menu_id uuid NOT NULL REFERENCES menus (id) ON DELETE CASCADE,
    reason text NOT NULL,
    details text NOT NULL DEFAULT '',
    created_at timestamptz NOT NULL DEFAULT now(),
    resolved_at timestamptz
);

CREATE TABLE IF NOT EXISTS usage_daily (
    day date PRIMARY KEY,
    extractions integer NOT NULL DEFAULT 0,
    translations integer NOT NULL DEFAULT 0,
    neurons integer NOT NULL DEFAULT 0
);

INSERT INTO schema_version (version) VALUES (1) ON CONFLICT DO NOTHING;
