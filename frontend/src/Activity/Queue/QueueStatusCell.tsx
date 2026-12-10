import React from 'react';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import {
  QueueTrackedDownloadState,
  QueueTrackedDownloadStatus,
  StatusMessage,
} from 'typings/Queue';
import QueueStatus from './QueueStatus';
import styles from './QueueStatusCell.module.css';

interface QueueStatusCellProps {
  sourceTitle: string;
  status: string;
  trackedDownloadStatus?: QueueTrackedDownloadStatus;
  trackedDownloadState?: QueueTrackedDownloadState;
  statusMessages?: StatusMessage[];
  errorMessage?: string;
  children?: React.ReactNode;
}

function QueueStatusCell(props: QueueStatusCellProps) {
  const {
    sourceTitle,
    status,
    trackedDownloadStatus = 'ok',
    trackedDownloadState = 'downloading',
    statusMessages,
    errorMessage,
    children,
  } = props;

  return (
    <TableRowCell className={styles.status}>
      <div className={styles.icons}>
        <span className={styles.hiddenSlot}>{children}</span>
        <QueueStatus
          sourceTitle={sourceTitle}
          status={status}
          trackedDownloadStatus={trackedDownloadStatus}
          trackedDownloadState={trackedDownloadState}
          statusMessages={statusMessages}
          errorMessage={errorMessage}
          position="right"
        />
      </div>
    </TableRowCell>
  );
}

export default QueueStatusCell;
