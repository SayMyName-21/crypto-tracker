import os
import json
import psycopg2
from psycopg2.extras import Json
from typing import Any, Dict

# DB конекција via environment variables - поставете ги овие во вашата околина:
# ANALYSIS_DB_HOST, ANALYSIS_DB_PORT, ANALYSIS_DB_NAME, ANALYSIS_DB_USER, ANALYSIS_DB_PASS
def get_db_conn():
    import os
    host = os.getenv("ANALYSIS_DB_HOST", "localhost")
    port = int(os.getenv("ANALYSIS_DB_PORT", "5432"))
    db = os.getenv("ANALYSIS_DB_NAME", "crypto_data")
    user = os.getenv("ANALYSIS_DB_USER", "user")
    password = os.getenv("ANALYSIS_DB_PASS", "pass")
    conn = psycopg2.connect(host=host, port=port, dbname=db, user=user, password=password)
    return conn

def save_analysis_result(symbol: str, timeframe: str, analysis_type: str, result: Dict[str, Any]):
    conn = get_db_conn()
    cur = conn.cursor()
    sql = """
    INSERT INTO analysis_results (symbol, timeframe, analysis_type, result)
    VALUES (%s, %s, %s, %s)
    """
    cur.execute(sql, (symbol, timeframe, analysis_type, Json(result)))
    conn.commit()
    cur.close()
    conn.close()
