import React from 'react';

function TenantList({ tenants, onCreateTenant, onViewTenant }) {
  return (
    <div style={styles.container}>
      <div style={styles.headerRow}>
        <h2 style={styles.subtitle}>All Tenants ({tenants.length})</h2>
        <button onClick={onCreateTenant} style={styles.createButton}>
          + Create New Tenant
        </button>
      </div>

      <div style={styles.tableContainer}>
        <table style={styles.table}>
          <thead>
            <tr style={styles.headerRow}>
              <th style={styles.th}>Tenant ID</th>
              <th style={styles.th}>Name</th>
              <th style={styles.th}>Domain</th>
              <th style={styles.th}>Database Mode</th>
              <th style={styles.th}>Users</th>
              <th style={styles.th}>Status</th>
              <th style={styles.th}>Actions</th>
            </tr>
          </thead>
          <tbody>
            {tenants.map((tenant) => (
              <tr key={tenant.tenantId} style={styles.row}>
                <td style={styles.td}>{tenant.tenantId}</td>
                <td style={styles.td}>{tenant.name}</td>
                <td style={styles.td}>{tenant.domain}</td>
                <td style={styles.td}>
                  <span style={tenant.databaseMode === 'Dedicated' ? styles.badgeDedicated : styles.badgeShared}>
                    {tenant.databaseMode}
                  </span>
                </td>
                <td style={styles.td}>{tenant.userCount}</td>
                <td style={styles.td}>
                  <span style={tenant.isActive ? styles.badgeActive : styles.badgeInactive}>
                    {tenant.isActive ? 'Active' : 'Inactive'}
                  </span>
                </td>
                <td style={styles.td}>
                  <button
                    onClick={() => onViewTenant(tenant)}
                    style={styles.viewButton}
                  >
                    View Details
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

const styles = {
  container: {
    backgroundColor: 'white',
    borderRadius: '8px',
    boxShadow: '0 2px 4px rgba(0,0,0,0.1)',
    padding: '20px',
  },
  headerRow: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: '20px',
  },
  subtitle: {
    fontSize: '24px',
    fontWeight: 'bold',
    color: '#333',
  },
  createButton: {
    padding: '12px 24px',
    backgroundColor: '#28a745',
    color: 'white',
    border: 'none',
    borderRadius: '5px',
    cursor: 'pointer',
    fontSize: '16px',
    fontWeight: 'bold',
  },
  tableContainer: {
    overflowX: 'auto',
  },
  table: {
    width: '100%',
    borderCollapse: 'collapse',
  },
  th: {
    textAlign: 'left',
    padding: '12px',
    backgroundColor: '#f8f9fa',
    borderBottom: '2px solid #dee2e6',
    fontWeight: 'bold',
    color: '#495057',
  },
  row: {
    borderBottom: '1px solid #dee2e6',
  },
  td: {
    padding: '12px',
  },
  badgeShared: {
    padding: '4px 8px',
    backgroundColor: '#e3f2fd',
    color: '#1976d2',
    borderRadius: '4px',
    fontSize: '12px',
    fontWeight: 'bold',
  },
  badgeDedicated: {
    padding: '4px 8px',
    backgroundColor: '#fff3e0',
    color: '#f57c00',
    borderRadius: '4px',
    fontSize: '12px',
    fontWeight: 'bold',
  },
  badgeActive: {
    padding: '4px 8px',
    backgroundColor: '#d4edda',
    color: '#155724',
    borderRadius: '4px',
    fontSize: '12px',
    fontWeight: 'bold',
  },
  badgeInactive: {
    padding: '4px 8px',
    backgroundColor: '#f8d7da',
    color: '#721c24',
    borderRadius: '4px',
    fontSize: '12px',
    fontWeight: 'bold',
  },
  viewButton: {
    padding: '6px 12px',
    backgroundColor: '#007bff',
    color: 'white',
    border: 'none',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '14px',
  },
};

export default TenantList;