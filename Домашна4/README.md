# Домашна 3

## Структура

```
src/
├── analysis/
│   ├── technical.py					# Технички индикатори и сигнали
│   ├── lstm_predict.py					# Data preprocessing, LSTM тренирање & предвидување
│   ├── onchain_sentiment.py				# On-chain метрики + sentiment pipeline (Transformers)
│   ├── utils.py					# Споледени помошни функции (scalers, metrics)
│   ├── models/						# Снимени LSTM модели, скалери
│   ├── db.py						# Async PostgreSQL интеракции
│   ├── api.py						# FastAPI endpoints за сите анализи analyses
│   ├── run_analysis.py					# CLI за извршување на анализите
│   ├── .env						# Environment variables (DB credentials, API keys)
│   └── schema.sql					# DB schema
```



## DB Шема

```sql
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
```

## Техничка Анализа
### Oscillators

- RSIIndicator
- StochasticOscillator
- MACD
- ADXIndicator
- CCI (simple)

### Moving Averages

- SMA
- EMA
- WMA
- Bollinger Band High / Low
- Volatility SMA

## LSTM модел (PyTorch)

- Data preprocessing со MinMaxScaler
- Архитектура на моделот:
	- LSTM(64) → Dropout(0.2) → LSTM(32) → Dense(1)
- GPU поддршка со CUDA
- Training & prediction pipelines интегрирани во FastAPI

## On-Chain & Сентимент Анализа
### On-Chain Метрики

- Etherscan API (ETH)
- Blockchain.com API (BTC)
- Optional: Glassnode, Santiment, LunarCrush, Dune Analytics

### Сентимент Анализа

- Reddit: Pushshift API
- Twitter/X API (v2)
- RSS / NewsAPI
- Transformers sentiment pipeline (`distilbert-base-uncased-finetuned-sst-2-english`)
- Се извршува на GPU доколку е возможно

## Клучни Библиотеки / Алатки

- Python 3.13
- PyTorch (CUDA)
- Transformers (Hugging Face)
- FastAPI + Uvicorn (web server)
- Asyncpg (PostgreSQL async client)
- Polars & Pandas (dataframes)
- Scikit-learn (scalers, metrics)
- Requests (API calls)

## Користење
### Стартување на API серверот
```bash
uvicorn src.analysis.api:app --reload --port 8000
```

### Пример API Endpoints
```bash
/analysis/technical?symbol=BTC&timeframe=1d
/analysis/lstm?symbol=BTC&timeframe=1d
/analysis/sentiment?symbol=BTC&timeframe=1d
```