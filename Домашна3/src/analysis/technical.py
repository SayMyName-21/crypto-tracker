import pandas as pd
import numpy as np
from ta.momentum import RSIIndicator, StochasticOscillator, AwesomeOscillator
from ta.trend import MACD, ADXIndicator
from ta.volume import VolumeWeightedAveragePrice
from ta.volatility import BollingerBands
from ta.utils import dropna

def compute_indicators(df: pd.DataFrame) -> pd.DataFrame:
    """
    df: мора да содржи ['datetime','open','high','low','close','volume'], datetime idx или column
    враќа df со индикатор-колони
    """
    df = df.copy()
    df = df.sort_values('datetime').reset_index(drop=True)
    df = dropna(df)

    # осцилатори
    df['rsi_14'] = RSIIndicator(df['close'], window=14).rsi()
    stoch = StochasticOscillator(df['high'], df['low'], df['close'], window=14, smooth_window=3)
    df['stoch_k'] = stoch.stoch()
    macd = MACD(df['close'])
    df['macd'] = macd.macd()
    df['macd_signal'] = macd.macd_signal()
    adx = ADXIndicator(df['high'], df['low'], df['close'], window=14)
    df['adx'] = adx.adx()
    # CCI (едноставен)
    df['typical_price'] = (df['high'] + df['low'] + df['close']) / 3
    df['cci_20'] = (df['typical_price'] - df['typical_price'].rolling(20).mean()) / (0.015 * df['typical_price'].rolling(20).std())

    # moving averages
    df['sma_20'] = df['close'].rolling(20).mean()
    df['ema_20'] = df['close'].ewm(span=20, adjust=False).mean()
    weights = np.arange(1, 21)
    df['wma_20'] = df['close'].rolling(20).apply(lambda x: np.dot(x, weights)/weights.sum(), raw=True)
    bb = BollingerBands(df['close'], window=20, window_dev=2)
    df['bb_h'] = bb.bollinger_hband()
    df['bb_l'] = bb.bollinger_lband()
    # volume MA
    df['vol_sma_20'] = df['volume'].rolling(20).mean()

    return df

def generate_signal(df: pd.DataFrame) -> pd.DataFrame:
    """
    Едноставни rule-based сигнали: го враќа последниот ред со вредност за 'signal' од множеството {'buy','sell','hold'}
    Пример: MACD cross + RSI < 30 -> buy; RSI>70 -> sell; else hold.
    """
    df = df.copy()
    df['signal'] = 'hold'
    # macd cross
    macd_cross = (df['macd'] > df['macd_signal']) & (df['macd'].shift(1) <= df['macd_signal'].shift(1))
    macd_cross_sell = (df['macd'] < df['macd_signal']) & (df['macd'].shift(1) >= df['macd_signal'].shift(1))
    df.loc[macd_cross & (df['rsi_14'] < 50), 'signal'] = 'buy'
    df.loc[macd_cross_sell & (df['rsi_14'] > 50), 'signal'] = 'sell'
    # RSI extremes override
    df.loc[df['rsi_14'] < 30, 'signal'] = 'buy'
    df.loc[df['rsi_14'] > 70, 'signal'] = 'sell'
    return df
