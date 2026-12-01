"""Disposable SQLite verification of exported Room schemas; not a device Room-open test."""
from pathlib import Path
import json, sqlite3, tempfile, re

root = Path(__file__).resolve().parents[1]
schemas = root / 'android/app/schemas/com.elect3.mobdev.personalfinance.data.local.room.OwliDatabase'
old, new = [json.loads((schemas / f'{v}.json').read_text(encoding='utf-8'))['database'] for v in (3,4)]
source = (root / 'android/app/src/main/java/com/elect3/mobdev/personalfinance/data/local/room/OwliDatabase.kt').read_text(encoding='utf-8')
statement = re.search(r'MIGRATION_3_4_SQL[^\n]*listOf\("([^"]+)"\)', source).group(1)
checks = 0
def check(value, detail):
    global checks
    assert value, detail
    checks += 1
    print('PASS ' + detail)

with tempfile.TemporaryDirectory(prefix='owli-category-room-', ignore_cleanup_errors=True) as directory:
    connection = sqlite3.connect(str(Path(directory) / 'synthetic.db'))
    expected = sqlite3.connect(':memory:')
    for db, schema in [(connection,old),(expected,new)]:
        for entity in schema['entities']:
            table = entity['tableName']
            db.execute(entity['createSql'].replace('${TABLE_NAME}', table))
            for index in entity.get('indices', []):
                db.execute(index['createSql'].replace('${TABLE_NAME}', table))
    # Synthetic only: cover two accounts, synced/pending/rejected rows and uncertain request identities.
    for account in (1,2):
        connection.execute('INSERT INTO local_categories VALUES (?,?,?,?,?,?,?,?)',(account,7,'Expense','Preserved','#123ABC',1,0,123))
        for state in ('Synced','Pending','Rejected'):
            connection.execute('INSERT INTO local_transactions VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?)',(account,f'{account}-{state}',None,'Expense',7,'Preserved','12.34','PHP',None,'2026-12-01','Synthetic',state,123))
        connection.execute('INSERT INTO pending_requests VALUES (?,?,?,?)',(f'endpoint-account-{account}','/api/bills/1/pay','{"clientId":"synthetic"}',123))
    before={table:list(connection.execute(f'SELECT * FROM {table} ORDER BY 1,2')) for table in ('local_transactions','local_categories','pending_requests')}
    connection.execute(statement)
    for entity in new['entities']:
        table=entity['tableName']
        check(list(connection.execute(f'PRAGMA table_info({table})'))==list(expected.execute(f'PRAGMA table_info({table})')),f'{table}: exact schema-four columns/types/nullability/keys')
        check(list(connection.execute(f'PRAGMA index_list({table})'))==list(expected.execute(f'PRAGMA index_list({table})')),f'{table}: indexes retained')
    for table in ('local_transactions','pending_requests'):
        check(list(connection.execute(f'SELECT * FROM {table} ORDER BY 1,2'))==before[table],f'{table}: every existing value preserved')
    categories=list(connection.execute('SELECT * FROM local_categories ORDER BY 1,2'))
    check([row[:-1] for row in categories]==before['local_categories'] and all(row[-1] is None for row in categories),'categories: existing data preserved with nullable automatic icons')
    connection.execute("UPDATE local_categories SET iconKey='pill' WHERE accountId=1")
    check(connection.execute('SELECT iconKey FROM local_categories WHERE accountId=2').fetchone()[0] is None,'account-specific icon cache remains isolated')
    check(connection.execute('PRAGMA integrity_check').fetchone()[0]=='ok','SQLite integrity after migration')
    connection.close(); expected.close()
print(f'Room schema migration: {checks} passed, 0 failed; synthetic disposable SQLite only.')
