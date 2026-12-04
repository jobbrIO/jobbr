import React, { useMemo, ReactNode } from 'react';
import ApiClient from '../services/ApiClient';
import { ApiContext } from './useApi';

interface ApiProviderProps {
  children: ReactNode;
}

export const ApiProvider: React.FC<ApiProviderProps> = ({ children }) => {
  const apiClient = useMemo(() => new ApiClient(), []);

  return (
    <ApiContext.Provider value={{ apiClient }}>
      {children}
    </ApiContext.Provider>
  );
};
