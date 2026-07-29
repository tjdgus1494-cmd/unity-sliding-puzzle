CREATE TABLE players (
    id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    public_code CHAR(8) NOT NULL,
    legacy_local_code CHAR(8) NULL,
    status VARCHAR(16) NOT NULL DEFAULT 'active',
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
        ON UPDATE CURRENT_TIMESTAMP(6),
    last_seen_at_utc DATETIME(6) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_players_public_code (public_code),
    KEY idx_players_legacy_code (legacy_local_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE player_sessions (
    id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    player_id BIGINT UNSIGNED NOT NULL,
    token_hash BINARY(32) NOT NULL,
    device_id VARCHAR(64) NOT NULL,
    client_version VARCHAR(32) NULL,
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    last_used_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    expires_at_utc DATETIME(6) NOT NULL,
    revoked_at_utc DATETIME(6) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_player_sessions_token_hash (token_hash),
    KEY idx_player_sessions_player (player_id),
    CONSTRAINT fk_player_sessions_player
        FOREIGN KEY (player_id) REFERENCES players(id)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE legacy_migration_devices (
    device_id VARCHAR(64) NOT NULL,
    player_id BIGINT UNSIGNED NOT NULL,
    legacy_local_code CHAR(8) NOT NULL,
    migrated_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    PRIMARY KEY (device_id),
    CONSTRAINT fk_legacy_migration_player
        FOREIGN KEY (player_id) REFERENCES players(id)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE game_records (
    id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    record_uuid CHAR(36) NOT NULL,
    player_id BIGINT UNSIGNED NOT NULL,
    client_schema_version INT NOT NULL,
    stage_number SMALLINT UNSIGNED NOT NULL,
    grid_size TINYINT UNSIGNED NOT NULL,
    game_mode TINYINT UNSIGNED NOT NULL,
    game_difficulty TINYINT UNSIGNED NOT NULL,
    is_custom_hard_setup BOOLEAN NOT NULL DEFAULT FALSE,
    hard_rule_set_version INT NOT NULL DEFAULT 0,
    selected_start_perk TINYINT UNSIGNED NOT NULL DEFAULT 0,
    selected_hard_rules INT UNSIGNED NOT NULL DEFAULT 0,
    move_count INT UNSIGNED NOT NULL,
    clear_time_ms INT UNSIGNED NOT NULL,
    initial_time_limit_ms INT UNSIGNED NOT NULL DEFAULT 0,
    remaining_time_ms INT UNSIGNED NOT NULL DEFAULT 0,
    number_exchange_used BOOLEAN NOT NULL DEFAULT FALSE,
    jump_used BOOLEAN NOT NULL DEFAULT FALSE,
    used_optimal_hint BOOLEAN NOT NULL DEFAULT FALSE,
    assist_action_count INT UNSIGNED NOT NULL DEFAULT 0,
    board_seed INT NOT NULL DEFAULT 0,
    hard_rule_seed INT NOT NULL DEFAULT 0,
    eligible_for_leaderboard BOOLEAN NOT NULL DEFAULT TRUE,
    verification_status VARCHAR(24) NOT NULL DEFAULT 'client_validated',
    completed_at_utc DATETIME(6) NOT NULL,
    received_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    client_version VARCHAR(32) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_game_records_uuid (record_uuid),
    CONSTRAINT fk_game_records_player
        FOREIGN KEY (player_id) REFERENCES players(id)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
