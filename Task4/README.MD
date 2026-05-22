Реализована схема чтения журнала базы данных CRM с помощью Debezium.

После запуска docker-compose необходимо применить конфигурацию Debezium:

`bash ./debezium/connect.sh`


В clickhouse реализовано чтение сообщений из kafka, таблица и MV представлены в скирптах в файле:
Файл применяется при старте docker контейнера

./clickhouse/kafka_engine_table.sql

Записываются лишь сообщения R и C - INSERT и READ.

Для production-ready необходима так же обработка сообщений u и d


В тестовых целял создана команда для вставки данных в таблицу телеметрии протезов БД CRM

./crm-db/insert_100_new_rows.sh