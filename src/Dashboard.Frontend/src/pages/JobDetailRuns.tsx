import React from 'react';
import Runs from './Runs';

const JobDetailRuns: React.FC = () => {
  // The Runs component will automatically filter by jobId when the parameter is present
  return <Runs />;
};

export default JobDetailRuns;