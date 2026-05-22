#!/bin/bash

docker exec -i crm psql -U crm_user -d bionicpro_crm <<'EOF'

INSERT INTO emg_sensor_data
(
    user_id,
    prosthesis_type,
    muscle_group,
    signal_frequency,
    signal_duration,
    signal_amplitude,
    signal_time
)
SELECT
    floor(random() * 3 + 1)::int AS user_id,

    (ARRAY[
        'arm',
        'leg',
        'hand',
        'bioarm'
    ])[floor(random() * 4 + 1)] AS prosthesis_type,

    (ARRAY[
        'biceps',
        'triceps',
        'forearm',
        'shoulder'
    ])[floor(random() * 4 + 1)] AS muscle_group,

    (random() * 500 + 50)::int AS signal_frequency,

    (random() * 1000 + 100)::int AS signal_duration,

    round((random() * 100)::numeric, 2) AS signal_amplitude,

    NOW() - (random() * interval '30 days') AS signal_time

FROM generate_series(1, 100);

EOF