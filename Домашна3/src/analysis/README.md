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

## Technical analysis:
### Oscillators
```python
-RSIIndicator()
-StochasticOscillator()
-MACD()
-ADXIndicator()
-CCI(simple)
```

### Moving Averages
```python
-SMA
-EMA
-WMA
-Bollinger Band High
-Bollinger Band Low
-Vol SMA
```

## LSTM Predict:
### TensorFlow/Keras:
```python
-scaler = MinMaxScaler()
-model = Sequential([
	        LSTM(64, input_shape=(X_train.shape[1], X_train.shape[2]), return_sequences=True),
	        Dropout(0.2),
	        LSTM(32),
	    		Dense(1)
		])
-model.compile(optimizer='adam', loss='mse')
```

## On-chain & Sentiment
**On-chain извори:**
- Etherscan API (ETH), Blockchain.com (BTC), Glassnode/Santiment/LunarCrush (најчесто платени).
- Алтернатива: Dune Analytics queries (потребен OAuth), CoinGecko / CryptoCompare за некои метрики.

**Sentiment извори:**

- Twitter/X API (v2) - потребнен API key (ограничено).
- Reddit: Pushshift API (пристап до историски објави).
- RSS/News: NewsAPI (ограничено/платено).

Локален и брз метод: користење на `VADER`/`TextBlob` за брза sentiment оценка, или `transformers` sentiment pipeline за поголема точност.

```python
def fetch_reddit_mentions(subreddit: str, since_days=7):
    url = "https://api.pushshift.io/reddit/search/submission/"
    params = {"subreddit": subreddit, "size": 100, "after": f"{since_days}d"}
    r = requests.get(url, params=params, timeout=20).json()
    posts = r.get('data', [])
    df = pd.DataFrame(posts)
    return df

def compute_sentiment(texts: list):
    res = sent(texts, truncation=True)
    return res

def fetch_onchain_etherscan(api_key, address=None, start_block=None):
    base = "https://api.etherscan.io/api"
    params = {"module":"account", "action":"txlist", "address": address, "startblock":0, "endblock":99999999, "sort":"asc", "apikey":api_key}
    r = requests.get(base, params=params).json()
    return r
```