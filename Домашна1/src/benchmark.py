import asyncio
import time
from contextlib import contextmanager
from src.orchestrator import main as run_pipeline
from src.utils.database import get_db_pool
import argparse
import logging

logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

@contextmanager
def timer(name: str):
    """Context manager for timing operations"""
    start = time.perf_counter()
    yield
    elapsed = time.perf_counter() - start
    logger.info(f"(TIME) {name}: {elapsed:.2f} seconds")

async def benchmark(max_symbols: int, truncate_db: bool = False):
    """Run benchmark and return timing details"""
    if truncate_db:
        logger.info("Preparing clean database...")
        pool = await get_db_pool()
        async with pool.acquire() as conn:
            await conn.execute("TRUNCATE TABLE ohlcv;")
        await pool.close()
    
    start_time = time.perf_counter()
    total_rows = await run_pipeline()
    elapsed = time.perf_counter() - start_time
    
    rows_per_second = total_rows / elapsed if elapsed > 0 else 0
    
    return {
        'symbols': max_symbols,
        'rows': total_rows,
        'time': elapsed,
        'rows_per_sec': rows_per_second,
        'symbols_per_sec': max_symbols / elapsed if elapsed > 0 else 0
    }

async def run_multiple_benchmarks(max_symbols_list, truncate_db: bool = False):
    """Run benchmarks across different symbol counts"""
    results = {}
    
    for max_symbols in max_symbols_list:
        logger.info(f"\n{'='*50}")
        logger.info(f"BENCHMARK: {max_symbols} symbols")
        logger.info(f"{'='*50}")
        
        from src.utils.config import settings
        settings.max_symbols = max_symbols
        
        result = await benchmark(max_symbols, truncate_db)
        results[max_symbols] = result
        
        with open('benchmark_results.txt', 'a') as f:
            f.write(f"{max_symbols} symbols: {result['time']:.2f}s, "
                   f"{result['rows']:,} rows, "
                   f"{result['rows_per_sec']:.0f} rows/s\n")
        
        await asyncio.sleep(2)
    
    return results

def print_results_table(results: dict):
    """Print formatted benchmark results"""
    print("\n" + "="*80)
    print("BENCHMARK RESULTS SUMMARY")
    print("="*80)
    print(f"{'Symbols':<10} {'Time (s)':<12} {'Rows':<12} {'Rows/s':<12} {'Symbols/s':<12}")
    print("-"*80)
    
    for symbols, data in sorted(results.items()):
        print(f"{data['symbols']:<10} "
              f"{data['time']:<12.2f} "
              f"{data['rows']:<12,} "
              f"{data['rows_per_sec']:<12,.0f} "
              f"{data['symbols_per_sec']:<12,.2f}")
    
    print("="*80)

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Pipeline Performance Benchmark")
    parser.add_argument("--max-symbols", type=int, default=1000)
    parser.add_argument("--truncate-db", action="store_true", help="Start with empty database")
    parser.add_argument("--multiple", action="store_true", help="Run multiple benchmarks")
    parser.add_argument("--symbols", type=int, nargs='+', default=[10, 50, 100, 500, 1000],
                       help="Symbol counts for multiple benchmark")
    
    args = parser.parse_args()
    
    if args.multiple:
        results = asyncio.run(run_multiple_benchmarks(args.symbols, args.truncate_db))
        print_results_table(results)
    else:
        result = asyncio.run(benchmark(args.max_symbols, args.truncate_db))
        print_results_table({args.max_symbols: result})