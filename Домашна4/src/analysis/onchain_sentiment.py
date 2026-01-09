import requests
import pandas as pd
from transformers import pipeline

sentiment_pipe = pipeline(
    "sentiment-analysis",
    model="distilbert-base-uncased-finetuned-sst-2-english",
    device=0,  # GPU 0
    framework='pt'
)

def fetch_reddit_mentions(subreddit: str, since_days=7):
    url = "https://api.pushshift.io/reddit/search/submission/"
    params = {"subreddit": subreddit, "size": 100, "after": f"{since_days}d"}
    r = requests.get(url, params=params, timeout=20).json()
    posts = r.get('data', [])
    df = pd.DataFrame(posts)
    return df

def compute_sentiment(texts: list):
    if not texts:
        return []
    res = sentiment_pipe(texts, truncation=True)
    return res

def fetch_onchain_etherscan(api_key, address=None):
    base = "https://api.etherscan.io/api"
    params = {
        "module":"account",
        "action":"txlist",
        "address": address,
        "startblock":0,
        "endblock":99999999,
        "sort":"asc",
        "apikey": api_key
    }
    r = requests.get(base, params=params).json()
    return r
