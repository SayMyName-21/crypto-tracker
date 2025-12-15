import os
import asyncio
from fastapi import FastAPI, HTTPException, BackgroundTasks
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel
import pandas as pd
import traceback

# локални модули
from . import technical
from .lstm_predict import train_lstm, load_model_and_scaler, predict_future, create_sequences
from . import onchain_sentiment
from .db import get_db_pool, save_analysis_result

app = FastAPI(title="HW3 Analysis API")

# дозволува CORS од сите origins за демото (да се измени во продукција)
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["*"],
    allow_headers=["*"],
)

DATA_DIR = os.getenv("ANALYSIS_DATA_DIR", "src/analysis/data")
MODEL_ROOT = os.getenv("ANALYSIS_MODEL_ROOT", "src/analysis/models")
DEVICE = os.getenv("ANALYSIS_DEVICE", "cuda" if (os.getenv("CUDA_VISIBLE_DEVICES") or True) else "cpu")

class TrainParams(BaseModel):
    lookback: int = 30
    epochs: int = 30
    batch_size: int = 32
    lr: float = 1e-3

@app.on_event("startup")
async def startup_event():
    app.state.db_pool = await get_db_pool()

@app.on_event("shutdown")
async def shutdown_event():
    await app.state.db_pool.close()

def load_symbol_csv(symbol: str) -> pd.DataFrame:
    path = os.path.join(DATA_DIR, f"{symbol}.csv")
    if not os.path.exists(path):
        raise FileNotFoundError(f"CSV датотека не е пронајдена: {path}")
    df = pd.read_csv(path)
    if 'datetime' not in df.columns:
        raise ValueError("CSV-то мора да содржи колона 'datetime'")
    return df.sort_values("datetime").reset_index(drop=True)

@app.get("/api/technical/{symbol:path}")
async def api_technical(symbol: str, timeframe: str = "1d", save: bool = False):
    """
    Пресметува индикатори за симболот и timeframe-от. CSV мора да постои на src/analysis/data/{symbol}.csv
    timeframe: '1d','1w','1m'
    """
    try:
        df = load_symbol_csv(symbol)
        # aggregate timeframe ако е потребно (се претпоставува daily CSV)
        if timeframe != "1d":
            df = technical.aggregate_timeframe(df, timeframe)
        ind = technical.compute_indicators(df)
        ind = technical.generate_signal(ind)
        last = ind.iloc[-1].to_dict()
        if save:
            await save_analysis_result(app.state.db_pool, symbol, timeframe, "technical", last)
        return {"symbol": symbol, "timeframe": timeframe, "last": last}
    except Exception as e:
        traceback.print_exc()
        raise HTTPException(status_code=500, detail=str(e))

def blocking_train_lstm(symbol: str, lookback: int, epochs: int, batch_size: int, lr: float):
    df = load_symbol_csv(symbol)
    model, scaler = train_lstm(df, symbol, lookback=lookback, epochs=epochs, batch_size=batch_size, lr=lr, device=('cuda' if torch_cuda_available() else 'cpu'))
    return {"status": "trained", "symbol": symbol}

@app.post("/api/lstm/train/{symbol:path}")
async def api_lstm_train(symbol: str, params: TrainParams, background: bool = True):
    """
    Тренира LSTM за симболот. По default се извршува во позадина (не блокира). Ако background=false, се извршува синхроно.
    """
    if background:
        loop = asyncio.get_event_loop()
        loop.run_in_executor(None, blocking_train_lstm, symbol, params.lookback, params.epochs, params.batch_size, params.lr)
        return {"status": "started", "symbol": symbol}
    else:
        return blocking_train_lstm(symbol, params.lookback, params.epochs, params.batch_size, params.lr)

def torch_cuda_available():
    try:
        import torch
        return torch.cuda.is_available()
    except Exception:
        return False

@app.get("/api/lstm/predict/{symbol:path}")
async def api_lstm_predict(symbol: str, horizon: int = 7, lookback: int = 30, save: bool = False):
    """
    Предвидува наредни `horizon`-број на денови корситејќи го зачуваниот модел за симболот.
    """
    try:
        df = load_symbol_csv(symbol)
        preds = predict_future(symbol, df, horizon=horizon, lookback=lookback, device=('cuda' if torch_cuda_available() else 'cpu'))
        if save:
            await save_analysis_result(app.state.db_pool, symbol, "1d", "lstm", {"predictions": preds})
        return {"symbol": symbol, "predictions": preds}
    except FileNotFoundError as e:
        raise HTTPException(status_code=404, detail=str(e))
    except Exception as e:
        traceback.print_exc()
        raise HTTPException(status_code=500, detail=str(e))

@app.get("/api/sentiment/{symbol:path}")
async def api_sentiment(symbol: str, subreddit: str = None, since_days: int = 7, save: bool = False):
    """
    Едноставен сентимент: превзема reddit mentions (ако е наведен subreddit) и пресметува сентимент via transformers pipeline.
    """
    try:
        texts = []
        if subreddit:
            df = onchain_sentiment.fetch_reddit_mentions(subreddit, since_days=since_days)
            texts = df['text'].dropna().astype(str).tolist()
        # За демо: ако не е специфициран subreddit, враќа пример
        if not texts:
            texts = [
                f"{symbol} is mooning!",
                f"{symbol} price dump incoming..."
            ]
        res = onchain_sentiment.compute_sentiment(texts)
        if save:
            await save_analysis_result(app.state.db_pool, symbol, "1d", "onchain_sentiment", {"avg": sum([ (r['score'] if 'score' in r else 0) * (1 if r.get('label','').upper().startswith('P') else -1) for r in res]) / max(1,len(res)), "sample": res[:10]})
        return {"symbol": symbol, "sentiment": res}
    except Exception as e:
        traceback.print_exc()
        raise HTTPException(status_code=500, detail=str(e))

@app.post("/api/analyze/{symbol:path}")
async def api_full_analysis(symbol: str, timeframe: str = "1d"):
    """
    Извршува техничка -> зачувува -> тренира LSTM (во позадина) -> предвидува (откако моделот постои) -> сентимент.
    Овој endpoint веднаш враќа технички резултат и го префрла тренирањето во позадина.
    """
    try:
        # техничка (sync)
        df = load_symbol_csv(symbol)
        if timeframe != "1d":
            df_tf = technical.aggregate_timeframe(df, timeframe)
        else:
            df_tf = df
        ind = technical.compute_indicators(df_tf)
        ind = technical.generate_signal(ind)
        last = ind.iloc[-1].to_dict()
        await save_analysis_result(app.state.db_pool, symbol, timeframe, "technical", last)

        # започнува LSTM тренирање во позадина
        loop = asyncio.get_event_loop()
        loop.run_in_executor(None, blocking_train_lstm, symbol, 30, 30, 32, 1e-3)

        # sentiment (sync small demo)
        texts = [f"{symbol} technical signal: {last.get('signal')}"]
        sent = onchain_sentiment.compute_sentiment(texts)
        await save_analysis_result(app.state.db_pool, symbol, timeframe, "onchain_sentiment", {"sample": sent})

        return {"symbol": symbol, "technical": last, "message": "тренирањето е започнато во позадина"}
    except Exception as e:
        traceback.print_exc()
        raise HTTPException(status_code=500, detail=str(e))
