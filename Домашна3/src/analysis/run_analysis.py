import asyncio
import pandas as pd
from analysis import technical, lstm_predict, onchain_sentiment, db
import os

async def main():
    pool = await db.get_db_pool()
    symbol = "BTC"
    tf = "1d"
    
    # Вчитај историски податоци
    df = pd.read_csv(f"data/{symbol}.csv")
    
    # Техничка анализа
    df_ind = technical.compute_indicators(df)
    df_ind = technical.generate_signal(df_ind)
    await db.save_analysis_result(pool, symbol, tf, "technical", df_ind.tail(1).to_dict(orient='records')[0])
    
    # LSTM предвидување
    model, scaler = lstm_predict.train_lstm(df, symbol)
    # земи предвидување за последниот lookback период
    X, _ = lstm_predict.create_sequences(scaler.transform(df[['close','volume']].values.astype('float32')))
    last_input = torch.tensor(X[-1:]).cuda()
    pred = model(last_input).detach().cpu().numpy()[0][0]
    await db.save_analysis_result(pool, symbol, tf, "lstm", {"pred_close": float(pred)})

    # On-chain + sentiment
    texts = ["Bitcoin расте!", "Се очекува крахирање на маркетот!"]  # demo
    sentiment = onchain_sentiment.compute_sentiment(texts)
    await db.save_analysis_result(pool, symbol, tf, "onchain_sentiment", {"sentiment": sentiment})

    await pool.close()

if __name__ == "__main__":
    asyncio.run(main())
