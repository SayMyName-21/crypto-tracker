CREATE TABLE IF NOT EXISTS ohlcv (
    symbol VARCHAR(20) NOT NULL,
    timestamp TIMESTAMP WITH TIME ZONE NOT NULL,
    open NUMERIC(20, 8),
    high NUMERIC(20, 8),
    low NUMERIC(20, 8),
    close NUMERIC(20, 8),
    volume NUMERIC(40, 8),
    quote_volume NUMERIC(40, 8),
    n_trades INTEGER,
    range NUMERIC(20, 8),
    change NUMERIC(20, 8),
    PRIMARY KEY (symbol, timestamp)
);

CREATE INDEX idx_symbol ON ohlcv(symbol);
CREATE INDEX idx_timestamp ON ohlcv(timestamp);