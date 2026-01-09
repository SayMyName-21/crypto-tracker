import asyncpg
import os
import json

DB_USER = os.getenv("DB_USER", "postgres")
DB_PASSWORD = os.getenv("DB_PASSWORD", "admin")
DB_HOST = os.getenv("DB_HOST", "localhost")
DB_PORT = int(os.getenv("DB_PORT", 5432))
DB_NAME = os.getenv("DB_NAME", "crypto_data")

async def get_db_pool():
    pool = await asyncpg.create_pool(
        host=DB_HOST,
        port=DB_PORT,
        user=DB_USER,
        password=DB_PASSWORD,
        database=DB_NAME,
        min_size=5,
        max_size=50,
    )
    return pool

async def save_analysis_result(pool, symbol: str, timeframe: str, analysis_type: str, result: dict):
    """
    Зачувува единствен резултат од одредена анализа во базата со податоци.
    """
    async with pool.acquire() as conn:
        await conn.execute(
            """
            INSERT INTO analysis_results(symbol, timeframe, analysis_type, result)
            VALUES($1, $2, $3, $4)
            """,
            symbol,
            timeframe,
            analysis_type,
            json.dumps(result)  # store as JSONB
        )
