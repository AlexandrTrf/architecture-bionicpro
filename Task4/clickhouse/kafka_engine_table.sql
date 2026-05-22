CREATE TABLE IF NOT EXISTS bionicpro.crm_kafka_queue (
    payload String
) ENGINE = Kafka
SETTINGS
    kafka_broker_list = 'kafka:29092',
    kafka_topic_list = 'crm.public.emg_sensor_data',
    kafka_group_name = 'clickhouse-consumer',
    kafka_format = 'JSONEachRow';
	
CREATE TABLE IF NOT EXISTS bionicpro.user_profiles_queue
(
    payload String
)
ENGINE = Kafka
SETTINGS
    kafka_broker_list = 'kafka:29092',
    kafka_topic_list = 'crm.public.user_profiles',
    kafka_group_name = 'clickhouse-consumer-user',
    kafka_format = 'JSONEachRow';	

CREATE TABLE IF NOT EXISTS bionicpro.cdc_report_data_mart (
    user_id UInt64,
    prosthesis_type  String,
    muscle_group String,
    signal_frequency UInt32,
    signal_duration UInt32,
    signal_amplitude Float32,
    signal_time DateTime,
    cdc_lsn UInt64,
    cdc_ingested_at DateTime DEFAULT now()
) ENGINE = ReplacingMergeTree(cdc_lsn)
ORDER BY (user_id, signal_time);

CREATE MATERIALIZED VIEW IF NOT EXISTS bionicpro.crm_to_mart TO bionicpro.cdc_report_data_mart AS
SELECT
    JSONExtractUInt(JSONExtractRaw(payload, 'after'), 'user_id')        AS user_id,
    JSONExtractString(JSONExtractRaw(payload, 'after'), 'prosthesis_type') AS prosthesis_type,
    JSONExtractString(JSONExtractRaw(payload, 'after'), 'muscle_group') AS muscle_group,
    JSONExtractUInt(JSONExtractRaw(payload, 'after'), 'signal_frequency')        AS signal_frequency,
    JSONExtractUInt(JSONExtractRaw(payload, 'after'), 'signal_duration')        AS signal_duration,
    JSONExtractFloat(JSONExtractRaw(payload, 'after'), 'signal_amplitude')        AS signal_amplitude,   
    fromUnixTimestamp64Micro(JSONExtractInt(JSONExtractRaw(payload, 'after'),'signal_time')) AS signal_time,
    JSONExtractUInt(JSONExtractRaw(payload, 'source'), 'lsn')           AS cdc_lsn
FROM bionicpro.crm_kafka_queue
WHERE JSONExtractString(payload, 'op') IN ('c', 'u', 'r');


CREATE MATERIALIZED VIEW IF NOT EXISTS bionicpro.crm_users_to_user_profiles TO bionicpro.user_profiles AS
SELECT
    JSONExtractUInt(JSONExtractRaw(payload, 'after'), 'user_id')        AS user_id,
    JSONExtractString(JSONExtractRaw(payload, 'after'), 'subject_id') AS subject_id,
    JSONExtractString(JSONExtractRaw(payload, 'after'), 'email') AS email,
	JSONExtractString(JSONExtractRaw(payload, 'after'), 'first_name') AS first_name,
	JSONExtractString(JSONExtractRaw(payload, 'after'), 'last_name') AS last_name,
	JSONExtractString(JSONExtractRaw(payload, 'after'), 'identity_provider') AS identity_provider,
    JSONExtractUInt(JSONExtractRaw(payload, 'source'), 'lsn')           AS cdc_lsn
FROM bionicpro.user_profiles_queue
WHERE JSONExtractString(payload, 'op') IN ('c', 'u', 'r');


CREATE VIEW bionicpro.report_data_mart
(
    `user_id` UInt32,
    `subject_id` String,
    `email` String,
    `first_name` String,
    `last_name` String,
    `prosthesis_type` String,
    `muscle_group` String,
    `signal_frequency` UInt32,
    `signal_duration` UInt32,
    `signal_amplitude` Float32,
    `signal_time` DateTime
) AS
SELECT
    e.user_id,
    u.subject_id,
    u.email,
    u.first_name,
    u.last_name,
    e.prosthesis_type,
    e.muscle_group,
    e.signal_frequency,
    e.signal_duration,
    e.signal_amplitude,
    e.signal_time
FROM bionicpro.cdc_report_data_mart AS e
INNER JOIN bionicpro.user_profiles AS u ON e.user_id = u.user_id;