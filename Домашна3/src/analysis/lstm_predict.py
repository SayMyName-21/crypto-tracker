import numpy as np
import pandas as pd
from sklearn.preprocessing import MinMaxScaler
from tensorflow.keras.models import Sequential
from tensorflow.keras.layers import LSTM, Dense, Dropout
from tensorflow.keras.callbacks import EarlyStopping
from sklearn.metrics import mean_squared_error, mean_absolute_percentage_error, r2_score
import json, os

def create_sequences(data, lookback=30):
    X, y = [], []
    for i in range(len(data) - lookback):
        X.append(data[i:i+lookback])
        y.append(data[i+lookback, 0])  # close на предвидување
    return np.array(X), np.array(y)

def train_lstm(df: pd.DataFrame, symbol: str, lookback=30, epochs=50, batch_size=32):
    # користи ['close','volume'] или повеќе features
    data = df[['close','volume']].values.astype('float32')
    scaler = MinMaxScaler()
    data_scaled = scaler.fit_transform(data)
    X, y = create_sequences(data_scaled, lookback)
    split = int(0.7 * len(X))
    X_train, X_val = X[:split], X[split:]
    y_train, y_val = y[:split], y[split:]

    model = Sequential([
        LSTM(64, input_shape=(X_train.shape[1], X_train.shape[2]), return_sequences=True),
        Dropout(0.2),
        LSTM(32),
        Dense(1)
    ])
    model.compile(optimizer='adam', loss='mse')
    es = EarlyStopping(monitor='val_loss', patience=5, restore_best_weights=True)
    model.fit(X_train, y_train, validation_data=(X_val, y_val), epochs=epochs, batch_size=batch_size, callbacks=[es])

    # предвидувања
    pred_val = model.predict(X_val).flatten()
    # инверзен scale (само за close)
    # низа со форма (n,2) пополнета со нули, заменета прва колона со pred и потоа inverse_transform
    dummy = np.zeros((len(pred_val), data.shape[1]))
    dummy[:,0] = pred_val
    inv_pred = scaler.inverse_transform(dummy)[:,0]
    dummy_y = np.zeros((len(y_val), data.shape[1])); dummy_y[:,0] = y_val
    inv_y = scaler.inverse_transform(dummy_y)[:,0]

    rmse = mean_squared_error(inv_y, inv_pred, squared=False)
    mape = mean_absolute_percentage_error(inv_y, inv_pred)
    r2 = r2_score(inv_y, inv_pred)

    # зачувување на моделот + скалер
    model_dir = f"src/analysis/models/{symbol}"
    os.makedirs(model_dir, exist_ok=True)
    model.save(f"{model_dir}/lstm.h5")
    # зачувување на скалерот
    import joblib
    joblib.dump(scaler, f"{model_dir}/scaler.gz")

    return {"rmse": float(rmse), "mape": float(mape), "r2": float(r2)}
