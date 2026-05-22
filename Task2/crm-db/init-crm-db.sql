CREATE TABLE IF NOT EXISTS user_profiles (
                                             user_id SERIAL PRIMARY KEY,
                                             subject_id VARCHAR NOT NULL UNIQUE,
                                             email VARCHAR,
                                             first_name VARCHAR,
                                             last_name VARCHAR,
                                             birthday VARCHAR,
                                             identity_provider VARCHAR,
                                             created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
    );

CREATE INDEX IF NOT EXISTS idx_user_profiles_subject_id ON user_profiles(subject_id);

INSERT INTO user_profiles (subject_id, email, first_name, last_name, identity_provider, created_at, updated_at)
VALUES
    ('158b054f-7a0d-4097-868d-f5a1ecd75289', 'prothetic1@example.com', 'Prothetic', 'One', 'keycloak', '2026-02-14 10:39:45.097133+00', '2026-02-14 10:39:45.097133+00'),
    ('f8107e93-024a-4bdd-9ed3-0d3eaa85fe14', 'prothetic2@example.com', 'Prothetic', 'Two', 'keycloak', '2026-02-14 10:40:58.766963+00', '2026-02-14 10:40:58.766963+00'),
    ('2ffaa56c-50fd-409f-a2b4-6c6d6e68d902', 'prothetic3@example.com', 'Prothetic', 'Three', 'keycloak', '2026-02-14 10:43:53.443978+00', '2026-02-14 10:43:53.443978+00')
    ON CONFLICT (subject_id) DO NOTHING;


-- Таблица данных миодатчиков
CREATE TABLE IF NOT EXISTS emg_sensor_data (
                                               user_id INTEGER,
                                               prosthesis_type VARCHAR,
                                               muscle_group VARCHAR,
                                               signal_frequency INTEGER,
                                               signal_duration INTEGER,
                                               signal_amplitude DECIMAL(5,2),
    signal_time TIMESTAMP
    );

-- Загрузка данных из CSV
COPY emg_sensor_data (user_id, prosthesis_type, muscle_group, signal_frequency, signal_duration, signal_amplitude, signal_time)
    FROM '/docker-entrypoint-initdb.d/olap.csv'
    DELIMITER ','
    CSV HEADER;