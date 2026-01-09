from pydantic_settings import BaseSettings
from typing import Optional

class Settings(BaseSettings):
    db_host: str = "localhost"
    db_port: int = 5432
    db_name: str = "cryptocurrencies"
    db_user: str = "postgres"
    db_password: str = "psqladmin"
    
    exchange_id: str = "binance"
    api_key: Optional[str] = None
    api_secret: Optional[str] = None
    
    max_symbols: int = 1000
    max_workers: int = 16
    batch_size: int = 30
    
    max_retries: int = 3
    retry_delay: float = 1.0
    
    request_delay: float = 0.1
    
    class Config:
        env_file = ".env"

settings = Settings()