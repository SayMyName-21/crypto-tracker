# Домашна 3

## Structure:
```bash
src/analysis/
  technical.py			# compute indicators + signals
  lstm_predict.py		# data prep, model train, predict
  onchain_sentiment.py	# fetch on-chain metrics + sentiment pipeline
  utils.py				# shared helpers (scaler, metrics)
  models/				# saved LSTM models, scalers

```

## DB schema:
```sql
CREATE TABLE IF NOT EXISTS analysis_results (
  id SERIAL PRIMARY KEY,
  symbol VARCHAR(32) NOT NULL,
  timeframe VARCHAR(16) NOT NULL, -- '1d','1w','1m'
  analysis_type VARCHAR(32) NOT NULL, -- 'technical','lstm','onchain_sentiment'
  result JSONB NOT NULL,
  created_at TIMESTAMPTZ DEFAULT now()
);
CREATE INDEX idx_analysis_symbol ON analysis_results(symbol);
```

