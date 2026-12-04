import { createContext, useContext } from 'react';
import ApiClient from '../services/ApiClient';

export interface ApiContextType {
  apiClient: ApiClient;
}

export const ApiContext = createContext<ApiContextType | undefined>(undefined);

export const useApi = (): ApiContextType => {
  const context = useContext(ApiContext);
  if (context === undefined) {
    throw new Error('useApi must be used within an ApiProvider');
  }
  return context;
};
