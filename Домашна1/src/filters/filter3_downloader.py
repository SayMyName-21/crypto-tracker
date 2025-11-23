# src/filters/filter3_downloader.py
import asyncio
import ccxt.async_support as ccxt
from datetime import datetime
from typing import List, Optional
from src.utils.config import settings
import logging
import math
import random

logger = logging.getLogger(__name__)
logger.setLevel(logging.INFO)

class OHLCVDownloader:
    """
    Асинхрон downloader дизајниран да биде повикуван конкурентно од повеќе субрутини.
    Креира свеж CCXT асинхрон клиент за секој fetch_range повик за да избегне shared-state проблеми.
    """

    def __init__(self, exchange_id: str = None, request_delay: Optional[float] = None):
        self.exchange_id = exchange_id or settings.exchange_id
        self.request_delay = request_delay if (request_delay is not None) else getattr(settings, "request_delay", 0.05)
        self.max_retries = getattr(settings, "max_retries", 3)
        self.retry_backoff_base = 1.5

    async def _make_client(self):
        """Креира свежа инстанца на CCXT асинхрон клиент"""
        cls = getattr(ccxt, self.exchange_id)
        client = cls({'enableRateLimit': True})
        return client

    async def _fetch_with_retries(self, client, symbol: str, timeframe: str, since: int, limit: int):
        """Едноставно се обидува повторно (повлекува) во циклус врз client.fetch_ohlcv"""
        attempt = 0
        while True:
            try:
                return await client.fetch_ohlcv(symbol, timeframe, since, limit)
            except ccxt.RateLimitExceeded as e:
                attempt += 1
                logger.warning(f"(RL) {symbol}: RateLimitExceeded (обид {attempt})")
                if attempt >= self.max_retries:
                    raise
                delay = min(self.retry_backoff_base ** attempt, 60.0) * (0.8 + random.random() * 0.4)
                await asyncio.sleep(delay)
            except ccxt.NetworkError as e:
                attempt += 1
                logger.warning(f"(NET) {symbol}: NetworkError (обид {attempt}) {str(e)[:120]}")
                if attempt >= self.max_retries:
                    raise
                delay = min(self.retry_backoff_base ** attempt, 60.0) * (0.8 + random.random() * 0.4)
                await asyncio.sleep(delay)
            except ccxt.BadSymbol:
                logger.error(f"(X) {symbol}: BadSymbol")
                raise
            except Exception as e:
                attempt += 1
                logger.warning(f"(EX) {symbol}: Exchange error (обид {attempt}) {str(e)[:120]}")
                if attempt >= self.max_retries:
                    raise
                await asyncio.sleep(1.0 * attempt)

    async def fetch_range(self, symbol: str, start: datetime, end: datetime) -> List[list]:
        """
        Превзема OHLCV свеќички меѓу start и end (и двете се datetime).
        Враќа листа на чисти OHLCV редици како CCXT return-и: [ts_ms, open, high, low, close, volume]
        Овој метод креира сопствен CCXT клиент и го затвора. Заради тоа е безбеден да се повика конкурентно.
        """
        client = await self._make_client()
        try:
            try:
                markets = await client.fetch_markets()
                market = next((m for m in markets if m.get('symbol') == symbol), None)
                if market and market.get('created'):
                    listing_ms = market['created']
                    listing_date = datetime.fromtimestamp(listing_ms / 1000)
                    if listing_date > start:
                        logger.info(f"{symbol} наведен на {listing_date.date()}, прилагодување на start на {start.date()}")
                        start = listing_date
            except Exception:
                pass

            since = int(start.timestamp() * 1000)
            end_ms = int(end.timestamp() * 1000)
            if since >= end_ms:
                logger.warning(f"(>>) {symbol}: start >= end -> skip")
                return []

            all_candles: List[list] = []
            consecutive_empty = 0
            max_empty = 3

            logger.info(f"(v) {symbol}: превземање од {start.date()} до {end.date()}")

            while since < end_ms and consecutive_empty < max_empty:
                await asyncio.sleep(self.request_delay)

                try:
                    candles = await self._fetch_with_retries(client, symbol, '1d', since, 1000)
                except ccxt.BadSymbol:
                    logger.error(f"(X) {symbol}: BadSymbol - исфрлање")
                    return []
                except Exception as e:
                    logger.error(f"(X) {symbol}: грешка во превземање - {str(e)[:120]}")
                    break

                if not candles:
                    consecutive_empty += 1
                    logger.warning(f"(!) {symbol}: празен одговор #{consecutive_empty}")
                    since += 30 * 24 * 60 * 60 * 1000
                    continue

                consecutive_empty = 0

                valid = [c for c in candles if since <= c[0] <= end_ms]
                if valid:
                    all_candles.extend(valid)

                last_ts = candles[-1][0]
                next_since = last_ts + 24 * 60 * 60 * 1000
                if next_since <= since:
                    logger.error(f"(>>) {symbol}: timestamp не продолжува, прекинување")
                    break
                since = next_since

            logger.info(f"(::) {symbol}: вкупно {len(all_candles)} свеќички")
            return all_candles

        finally:
            try:
                await client.close()
            except Exception:
                pass
