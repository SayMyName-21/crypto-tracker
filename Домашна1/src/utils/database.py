import asyncpg
from src.utils.config import settings
import logging

logger = logging.getLogger(__name__)

async def get_db_pool():
    """
    Креирање на оптимизиран pool за поврзување со базата на податоци
    """
    # Use TCP/IP connection string
    dsn = f"postgresql://{settings.db_user}:{settings.db_password}@127.0.0.1:{settings.db_port}/{settings.db_name}"
    
    try:
        pool = await asyncpg.create_pool(
            dsn,
            host="127.0.0.1",
            port=settings.db_port,
            ssl=False,
            min_size=5,
            max_size=50,
            server_settings={"client_encoding": "UTF8"},
            command_timeout=60
        )
        
        logger.info("(V) Pool-от за базата на податоци е креиран успешно")
        return pool
        
    except Exception as e:
        logger.error(f"(X) Неуспешно поврзување со базата на податоци: {e}")
        logger.error(f"DSN: postgresql://{settings.db_user}:***@127.0.0.1:{settings.db_port}/{settings.db_name}")
        raise