import torch
import torch.nn as nn
import torch.optim as optim
import numpy as np
import os
import joblib
from sklearn.preprocessing import MinMaxScaler
import pandas as pd

MODEL_ROOT = os.getenv("ANALYSIS_MODEL_ROOT", "src/analysis/models")

class LSTMModel(nn.Module):
    def __init__(self, input_dim=2, hidden_dim=64, num_layers=2, output_dim=1):
        super().__init__()
        self.lstm = nn.LSTM(input_dim, hidden_dim, num_layers, batch_first=True)
        self.fc = nn.Linear(hidden_dim, output_dim)

    def forward(self, x):
        out, _ = self.lstm(x)
        out = out[:, -1, :]
        out = self.fc(out)
        return out

def create_sequences(data, lookback=30):
    X, y = [], []
    for i in range(len(data) - lookback):
        X.append(data[i:i+lookback])
        y.append(data[i+lookback, 0])
    return np.array(X), np.array(y)

def train_lstm(df: pd.DataFrame, symbol: str, lookback=30, epochs=50, batch_size=32, lr=1e-3, device='cuda'):
    if device == 'cuda' and not torch.cuda.is_available():
        device = 'cpu'
    data = df[['close', 'volume']].values.astype('float32')
    scaler = MinMaxScaler()
    data_scaled = scaler.fit_transform(data)
    X, y = create_sequences(data_scaled, lookback)
    if len(X) < 10:
        raise ValueError("Недоволно примероци за тренирање на LSTM")

    split = int(0.7 * len(X))
    X_train, X_val = X[:split], X[split:]
    y_train, y_val = y[:split], y[split:]

    X_train_t = torch.tensor(X_train, dtype=torch.float32).to(device)
    y_train_t = torch.tensor(y_train, dtype=torch.float32).to(device)
    X_val_t = torch.tensor(X_val, dtype=torch.float32).to(device)
    y_val_t = torch.tensor(y_val, dtype=torch.float32).to(device)

    model = LSTMModel(input_dim=X_train.shape[2]).to(device)
    optimizer = optim.Adam(model.parameters(), lr=lr)
    criterion = nn.MSELoss()
    scaler_amp = torch.cuda.amp.GradScaler() if device == 'cuda' else None

    for epoch in range(epochs):
        model.train()
        optimizer.zero_grad()
        if device == 'cuda':
            with torch.cuda.amp.autocast():
                out = model(X_train_t)
                loss = criterion(out.flatten(), y_train_t)
            scaler_amp.scale(loss).backward()
            scaler_amp.step(optimizer)
            scaler_amp.update()
        else:
            out = model(X_train_t)
            loss = criterion(out.flatten(), y_train_t)
            loss.backward()
            optimizer.step()

        if epoch % 5 == 0 or epoch == epochs - 1:
            model.eval()
            with torch.no_grad():
                val_out = model(X_val_t)
                val_loss = criterion(val_out.flatten(), y_val_t).item()
            print(f"Epoch {epoch} train_loss={loss.item():.6f} val_loss={val_loss:.6f}")

    # Зачувување на model + scaler
    model_dir = os.path.join(MODEL_ROOT, symbol)
    os.makedirs(model_dir, exist_ok=True)
    torch.save(model.state_dict(), os.path.join(model_dir, "lstm.pt"))
    joblib.dump(scaler, os.path.join(model_dir, "scaler.gz"))
    return model, scaler

def load_model_and_scaler(symbol: str, device: str = 'cuda'):
    model_dir = os.path.join(MODEL_ROOT, symbol)
    model_path = os.path.join(model_dir, "lstm.pt")
    scaler_path = os.path.join(model_dir, "scaler.gz")
    if not os.path.exists(model_path) or not os.path.exists(scaler_path):
        raise FileNotFoundError("Model or scaler not found")
    scaler = joblib.load(scaler_path)
    # ги превзема димензиите на влезот од scaler доколку е возможно (претпоставуваме 2)
    model = LSTMModel(input_dim=2)
    if device == 'cuda' and torch.cuda.is_available():
        model.load_state_dict(torch.load(model_path, map_location='cuda'))
        model.to('cuda')
    else:
        model.load_state_dict(torch.load(model_path, map_location='cpu'))
        model.to('cpu')
    model.eval()
    return model, scaler

def predict_future(symbol: str, recent_df: pd.DataFrame, horizon: int = 7, lookback: int = 30, device: str = 'cuda'):
    """
    Итеративно предвидува 'horizon' чекори во иднина. Излезите од моделот се scaled close, па така:
    - Трансформирање на recent_df via scaler соодветно на scaled space
    - Се користат последните lookback scaled редици како влез
    - За секој циклус: се предвидвуа p_scaled, се конвертира во оригиналниот облик со inverse_transform(dummy)
    - Се додаваат нови скалирани редици (predicted close + last scaled volume) во секвенцата
    """
    model, scaler = load_model_and_scaler(symbol, device=device)
    if device == 'cuda' and not torch.cuda.is_available():
        device = 'cpu'

    data = recent_df[['close', 'volume']].values.astype('float32')
    data_scaled = scaler.transform(data)
    if len(data_scaled) < lookback:
        raise ValueError("Недоволно податоци за предвидувањето")
    seq = list(data_scaled[-lookback:])  # листа со скалирани редици
    preds = []
    for _ in range(horizon):
        x = np.array(seq[-lookback:]).reshape(1, lookback, data_scaled.shape[1])
        x_t = torch.tensor(x, dtype=torch.float32).to(device)
        with torch.no_grad():
            out = model(x_t).cpu().numpy().flatten()[0]  # predicted scaled close
        # од inverse во original
        dummy_scaled = np.zeros((1, data_scaled.shape[1]))
        dummy_scaled[0, 0] = out
        # за другите колони (волумен) користи ја последната scaled вредност 
        dummy_scaled[0, 1] = seq[-1][1]
        inv = scaler.inverse_transform(dummy_scaled)[0, 0]
        preds.append(float(inv))
        # додади го наредната скалирана редица: имаме predicted inv (оригинална вредност) -> ни треба скалирана вредност
        next_row_orig = np.array([inv, scaler.inverse_transform(seq[-1].reshape(1, -1))[0,1]])  # се чува последниот оригинален волумен
        next_row_scaled = scaler.transform(next_row_orig.reshape(1, -1))[0]
        seq.append(next_row_scaled)
    return preds
