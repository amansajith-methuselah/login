import React, { useState, useEffect } from 'react';
import adminService from '../../services/adminService';
import TenantList from './TenantList';
import TenantDetails from './TenantDetails';
import CreateTenant from './CreateTenant';

function AdminDashboard({ user, onLogout }) {
  const [view, setView] = useState('list'); // 'list', 'details', 'create'
  const [tenants, setTenants] = useState([]);
  const [selectedTenant, setSelectedTenant] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  useEffect(() => {
    loadTenants();
  }, []);

  const loadTenants = async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await adminService.getAllTenants();
      setTenants(data);
    } catch (err) {
      setError('Failed to load tenants');
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  const handleViewTenant = (tenant) => {
    setSelectedTenant(tenant);
    setView('details');
  };

  const handleCreateTenant = () => {
    setView('create');
  };

  const handleBackToList = () => {
    setView('list');
    setSelectedTenant(null);
    loadTenants();
  };

  const handleCreateSuccess = () => {
    setView('list');
    loadTenants();
  };

  // ✅ NEW: Delete tenant handler
  const handleDeleteTenant = async (tenantId, tenantName) => {
    try {
      setLoading(true);
      await adminService.deleteTenant(tenantId);
      
      // Show success message
      alert(`Tenant "${tenantName}" deleted successfully`);
      
      // Reload tenant list
      await loadTenants();
    } catch (err) {
      console.error('Error deleting tenant:', err);
      alert(`Failed to delete tenant: ${err.message || 'Unknown error'}`);
      setLoading(false);
    }
  };

  return (
    <div style={styles.container}>
      {/* Header */}
      <header style={styles.header}>
        <div style={styles.headerContent}>
          <div style={styles.headerLeft}>
            <h1 style={styles.title}>🔧 Admin Portal</h1>
            <span style={styles.subtitle}>Multi-Tenant Management</span>
          </div>
          <div style={styles.headerRight}>
            <span style={styles.username}>
              👤 {user.username || user.claims?.name || 'Admin'}
            </span>
            <button onClick={onLogout} style={styles.logoutButton}>
              Logout
            </button>
          </div>
        </div>
      </header>

      {/* Navigation Breadcrumb */}
      {view !== 'list' && (
        <div style={styles.breadcrumb}>
          <button onClick={handleBackToList} style={styles.backButton}>
            ← Back to Tenant List
          </button>
        </div>
      )}

      {/* Main Content */}
      <main style={styles.main}>
        {loading && view === 'list' && (
          <div style={styles.loading}>
            <div style={styles.spinner}></div>
            <p>Loading tenants...</p>
          </div>
        )}

        {error && (
          <div style={styles.error}>
            ⚠️ {error}
          </div>
        )}

        {!loading && view === 'list' && (
          <TenantList
            tenants={tenants}
            onCreateTenant={handleCreateTenant}
            onViewTenant={handleViewTenant}
            onDeleteTenant={handleDeleteTenant}
          />
        )}

        {view === 'details' && selectedTenant && (
          <TenantDetails
            tenant={selectedTenant}
            onBack={handleBackToList}
          />
        )}

        {view === 'create' && (
          <CreateTenant
            onSuccess={handleCreateSuccess}
            onCancel={handleBackToList}
          />
        )}
      </main>

      {/* Footer */}
      <footer style={styles.footer}>
        <p>Admin Portal - Multi-Tenant Identity Management System</p>
      </footer>
    </div>
  );
}

const styles = {
  container: {
    minHeight: '100vh',
    backgroundColor: '#f5f5f5',
    display: 'flex',
    flexDirection: 'column',
  },
  header: {
    backgroundColor: '#1e3a8a',
    color: 'white',
    padding: '20px 40px',
    boxShadow: '0 2px 4px rgba(0,0,0,0.1)',
  },
  headerContent: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    maxWidth: '1400px',
    margin: '0 auto',
  },
  headerLeft: {
    display: 'flex',
    flexDirection: 'column',
    gap: '5px',
  },
  title: {
    margin: 0,
    fontSize: '28px',
    fontWeight: 'bold',
  },
  subtitle: {
    fontSize: '14px',
    opacity: 0.9,
  },
  headerRight: {
    display: 'flex',
    alignItems: 'center',
    gap: '20px',
  },
  username: {
    fontSize: '16px',
  },
  logoutButton: {
    padding: '10px 20px',
    backgroundColor: '#dc3545',
    color: 'white',
    border: 'none',
    borderRadius: '5px',
    cursor: 'pointer',
    fontSize: '14px',
    fontWeight: 'bold',
  },
  breadcrumb: {
    backgroundColor: 'white',
    padding: '15px 40px',
    borderBottom: '1px solid #dee2e6',
  },
  backButton: {
    padding: '8px 16px',
    backgroundColor: '#6c757d',
    color: 'white',
    border: 'none',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '14px',
  },
  main: {
    flex: 1,
    padding: '40px',
    maxWidth: '1400px',
    width: '100%',
    margin: '0 auto',
  },
  loading: {
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    justifyContent: 'center',
    minHeight: '400px',
    gap: '20px',
  },
  spinner: {
    width: '50px',
    height: '50px',
    border: '5px solid #f3f3f3',
    borderTop: '5px solid #1e3a8a',
    borderRadius: '50%',
    animation: 'spin 1s linear infinite',
  },
  error: {
    backgroundColor: '#f8d7da',
    color: '#721c24',
    padding: '20px',
    borderRadius: '5px',
    textAlign: 'center',
    fontSize: '16px',
  },
  footer: {
    backgroundColor: '#343a40',
    color: 'white',
    textAlign: 'center',
    padding: '20px',
    marginTop: 'auto',
  },
};

export default AdminDashboard;