import asyncpg
from src.utils.config import settings
import logging
from tenacity import retry, stop_after_attempt, wait_exponential, retry_if_exception_type

logger = logging.getLogger(__name__)

async def get_db_pool():
    """
    Креирање на оптимизиран pool за поврзување со базата на податоци
    """
    dsn = (
        f"postgresql://{settings.db_user}:{settings.db_password}@"
        f"{settings.db_host}:{settings.db_port}/{settings.db_name}"
    )

    @retry(
        stop=stop_after_attempt(8),
        wait=wait_exponential(multiplier=1, min=1, max=10),
        retry=retry_if_exception_type(asyncpg.PostgresConnectionError),
        before_sleep=lambda retry_state: logger.warning(
            f"DB connection attempt {retry_state.attempt_number} failed, retrying..."
        )
    )
    async def connect_with_retry():
        try:
            pool = await asyncpg.create_pool(
                dsn=dsn,
                min_size=5,
                max_size=50,
                server_settings={"client_encoding": "UTF8"},
                command_timeout=60,
                timeout=30,
            )
            logger.info("(V) Pool-от за базата на податоци е креиран успешно")
            return pool

        except Exception as e:
            logger.error(f"(X) Неуспешно поврзување со базата на податоци: {e}")
            logger.error(f"Used DSN: {dsn.replace(settings.db_password, '***')}")
            raise

    return await connect_with_retry()