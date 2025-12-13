CREATE TABLE IF NOT EXISTS analysis_results (
  id SERIAL PRIMARY KEY,
  symbol VARCHAR(32) NOT NULL,
  timeframe VARCHAR(16) NOT NULL, -- '1d','1w','1m'
  analysis_type VARCHAR(32) NOT NULL, -- 'technical','lstm','onchain_sentiment'
  result JSONB NOT NULL,
  created_at TIMESTAMPTZ DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_analysis_symbol ON analysis_results(symbol);
CREATE INDEX IF NOT EXISTS idx_analysis_result_gin ON analysis_results USING gin (result);
CREATE INDEX IF NOT EXISTS idx_analysis_symbol_type_time ON analysis_results(symbol, analysis_type, timeframe, created_at DESC);
