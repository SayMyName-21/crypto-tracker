import requests
import pandas as pd
from datetime import datetime, timedelta
from transformers import pipeline

# sentiment pipeline (мал/лесен)
sent = pipeline("sentiment-analysis", model="distilbert-base-uncased-finetuned-sst-2-english")

def fetch_reddit_mentions(subreddit: str, since_days=7):
    # Pushshift пример
    url = "https://api.pushshift.io/reddit/search/submission/"
    params = {"subreddit": subreddit, "size": 100, "after": f"{since_days}d"}
    r = requests.get(url, params=params, timeout=20).json()
    posts = r.get('data', [])
    df = pd.DataFrame(posts)
    return df

def compute_sentiment(texts: list):
    res = sent(texts, truncation=True)
    # res е листа од {'label':'POSITIVE'/'NEGATIVE','score':0.99}
    return res

def fetch_onchain_etherscan(api_key, address=None, start_block=None):
    # пример: get tx count или normal tx list
    base = "https://api.etherscan.io/api"
    params = {"module":"account", "action":"txlist", "address": address, "startblock":0, "endblock":99999999, "sort":"asc", "apikey":api_key}
    r = requests.get(base, params=params).json()
    return r
