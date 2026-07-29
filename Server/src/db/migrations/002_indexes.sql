CREATE INDEX idx_game_records_player_time
    ON game_records (player_id, completed_at_utc);

CREATE INDEX idx_leaderboard_moves
    ON game_records (
        stage_number,
        grid_size,
        game_difficulty,
        is_custom_hard_setup,
        eligible_for_leaderboard,
        hard_rule_set_version,
        move_count,
        clear_time_ms,
        id
    );

CREATE INDEX idx_leaderboard_time
    ON game_records (
        stage_number,
        grid_size,
        game_difficulty,
        is_custom_hard_setup,
        eligible_for_leaderboard,
        hard_rule_set_version,
        clear_time_ms,
        move_count,
        id
    );
