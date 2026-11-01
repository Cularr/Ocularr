import React from 'react';
import Label from 'Components/Label';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import Guid from 'typings/Guid';
import styles from './SelectSeriesRow.module.css';

interface SelectSeriesRowProps {
  title: string;
  foreignSeriesId: Guid;
  imdbId?: string;
  year: number;
}

function SelectSeriesRow({
  title,
  year,
  foreignSeriesId,
  imdbId,
}: SelectSeriesRowProps) {
  return (
    <>
      <VirtualTableRowCell className={styles.title}>
        {title}
      </VirtualTableRowCell>

      <VirtualTableRowCell className={styles.year}>{year}</VirtualTableRowCell>

      <VirtualTableRowCell className={styles.foreignSeriesId}>
        <Label>{foreignSeriesId}</Label>
      </VirtualTableRowCell>

      <VirtualTableRowCell className={styles.imdbId}>
        {imdbId ? <Label>{imdbId}</Label> : null}
      </VirtualTableRowCell>
    </>
  );
}

export default SelectSeriesRow;
