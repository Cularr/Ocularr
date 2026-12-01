import React from 'react';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import formatReleaseDate from 'Utilities/Date/formatReleaseDate';
import getRelativeReleaseDate from 'Utilities/Date/getRelativeReleaseDate';
import getReleaseDatePrecision from 'Utilities/Date/getReleaseDatePrecision';
import TableRowCell from './TableRowCell';
import styles from './RelativeDateCell.module.css';

interface ReleaseDateCellProps {
  className?: string;
  releaseDate?: string;
  releaseDateUtc?: string;
  component?: React.ElementType;
}

function ReleaseDateCell(props: ReleaseDateCellProps) {
  const {
    className = styles.cell,
    releaseDate,
    releaseDateUtc,
    component: Component = TableRowCell,
    ...otherProps
  } = props;

  const { showRelativeDates, shortDateFormat, longDateFormat, timeFormat } =
    useUiSettingsValues();

  if (!releaseDateUtc) {
    return <Component className={className} {...otherProps} />;
  }

  return (
    <Component
      className={className}
      title={
        getReleaseDatePrecision(releaseDate) === 'time'
          ? formatDateTime(releaseDateUtc, longDateFormat, timeFormat, {
              includeRelativeDay: !showRelativeDates,
            })
          : formatReleaseDate(
              releaseDate,
              releaseDateUtc,
              longDateFormat,
              timeFormat
            )
      }
      {...otherProps}
    >
      {getRelativeReleaseDate({
        releaseDate,
        releaseDateUtc,
        shortDateFormat,
        showRelativeDates,
        timeFormat,
      })}
    </Component>
  );
}

export default ReleaseDateCell;
