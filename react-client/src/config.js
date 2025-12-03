// ✅ Read from environment variables with fallback defaults
const config = {
  identityServerUrl: process.env.REACT_APP_IDENTITY_SERVER_URL || 'https://localhost:7140',
  bffServerUrl: process.env.REACT_APP_BFF_SERVER_URL || 'https://localhost:5001',
  baseDomain: process.env.REACT_APP_BASE_DOMAIN || 'localhost'
};

// ✅ Get current tenant from hostname
export const getCurrentTenant = () => {
  const host = window.location.hostname;
  const parts = host.split('.');
  
  // Check if hostname matches pattern: {tenant}.{baseDomain}
  if (parts.length > 1) {
    return parts[0]; // Return first part as tenant ID (e.g., "tenant1" from "tenant1.localhost")
  }
  
  return null; // No tenant (probably just "localhost")
};

// ✅ Get BFF URL for current tenant
export const getBffUrl = () => {
  const tenant = getCurrentTenant();
  if (tenant) {
    const bffUrl = new URL(config.bffServerUrl);
    return `${bffUrl.protocol}//${tenant}.${config.baseDomain}:${bffUrl.port}`;
  }
  return config.bffServerUrl;
};

// ✅ Get basic tenant info from hostname (before API call)
export const getTenantInfo = () => {
  const host = window.location.hostname;
  const parts = host.split('.');
  
  if (parts.length > 1 && parts[parts.length - 1] === config.baseDomain.split('.').pop()) {
    return {
      tenantId: parts[0],
      name: `${parts[0].charAt(0).toUpperCase() + parts[0].slice(1)}`,
      primaryColor: '#667eea',
      logoUrl: null
    };
  }
  
  return {
    tenantId: null,
    name: 'Demo App',
    primaryColor: '#667eea',
    logoUrl: null
  };
};

// ✅ Fetch tenant branding from backend API
export const fetchTenantInfo = async () => {
  const host = window.location.hostname;
  try {
    // Use configured identity server URL
    const response = await fetch(`${config.identityServerUrl}/api/admin/tenants/by-domain/${host}`, {
      method: 'GET',
      headers: { 'Content-Type': 'application/json' }
    });
    
    if (response.ok) {
      const data = await response.json();
      return {
        tenantId: data.tenantId,
        name: data.name,
        primaryColor: data.primaryColor || '#667eea',
        logoUrl: data.logoUrl
      };
    }
  } catch (error) {
    console.error('Error fetching tenant info:', error);
  }
  
  // Fallback to basic tenant info
  return getTenantInfo();
};

export default config;